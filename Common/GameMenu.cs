namespace Starter {
  using System;
  using System.Linq;
  using System.Threading;
  using System.Threading.Tasks;
  using Godot;
  using Photon.Client;
  using Photon.Deterministic;
  using Photon.Realtime;
  using Quantum;
  using Log = Quantum.Log;

  /// <summary>
  /// The in-game menu (the Unity sample's <c>UIGameMenu</c>): nickname and room fields, Play Online and Play Offline,
  /// Disconnect and Back to Menu, the corner button and Esc or Enter to open and close the panel. While the panel is
  /// closed the mouse is captured and <see cref="PlayerInput"/> reads the player's input, as the sample does with the
  /// cursor lock. The panel stays open while no session runs.
  /// <para>
  /// Opened from the main menu (<see cref="TakeOverSessionStart"/>), the menu starts the session with the values of the
  /// level's <see cref="Starter"/>, which it took out of the level: offline a local session; online the sample's
  /// matchmaking, which joins or creates a room whose <see cref="GameModeProperty"/> is this level's
  /// <see cref="GameModeIdentifier"/> (a lobby property, so a random join only finds rooms of the same game), then the
  /// online start of the addon (<c>InitForMultiplayer</c>, <see cref="QuantumRunner.StartGameAsync"/>). A failed start,
  /// a Disconnect and a lost connection reload the level, as the sample reloads its scene, and the reloaded menu shows
  /// why. Opened directly (the level runs by itself, or by the command line), the level's starter starts the session and
  /// the menu offers Disconnect and Back to Menu only.
  /// </para>
  /// Main thread: Godot's signals and Realtime's callbacks (<see cref="AsyncConfig.Global"/>) run there.
  /// </summary>
  public partial class GameMenu : CanvasLayer {
    /// <summary>The group of the menu node, through which the player's input finds it.</summary>
    public const string Group = "GameMenu";

    /// <summary>The room and lobby property that holds the game of a room.</summary>
    public const string GameModeProperty = "GameMode";

    /// <summary>Where the nickname is kept between runs (the sample's <c>PlayerPrefs</c> "PlayerName").</summary>
    const string SettingsPath = "user://player.cfg";

    /// <summary>The game this level is (the sample's <c>GameModeIdentifier</c>): online, only rooms of it are joined.</summary>
    [Export] public string GameModeIdentifier;

    /// <summary>The level's session starter: it starts the session when the level runs directly; from a menu its values do.</summary>
    [Export] public QuantumSessionStarter Starter;

    /// <summary>The panel the keys and the corner button toggle.</summary>
    [Export] public Control Panel;

    /// <summary>The room to join or create; empty for a random room of this game.</summary>
    [Export] public LineEdit RoomText;

    /// <summary>The local player's nickname.</summary>
    [Export] public LineEdit NicknameText;

    /// <summary>What the menu is doing, or why the last session ended.</summary>
    [Export] public Label StatusText;

    /// <summary>The Play buttons, shown while no session runs or starts.</summary>
    [Export] public Control StartGroup;

    /// <summary>The Disconnect button, shown while a session runs or starts.</summary>
    [Export] public Control DisconnectGroup;

    /// <summary>Why the last session ended, shown by the menu of the reloaded level.</summary>
    static string _shutdownStatus;

    bool _startsSession;
    CancellationTokenSource _startCancellation;
    RealtimeClient _client;
    IDisposable _disconnectListener;
    QuantumRunner _shownRunner;
    bool _leaving;

    /// <summary>Whether the panel is open: the player's input is ignored and the mouse is free.</summary>
    public bool IsOpen => Panel.Visible;

    /// <summary>
    /// Makes this menu start the level's session instead of the level's <see cref="Starter"/>: takes the starter out of
    /// the level before the level enters the tree, so it never starts, and keeps it for its values. Called by
    /// <see cref="Scenes.OpenLevel"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The menu has no starter, or is in the tree already.</exception>
    public void TakeOverSessionStart() {
      if (Starter == null || IsInsideTree()) {
        throw new InvalidOperationException($"{nameof(TakeOverSessionStart)} needs the menu's {nameof(Starter)} and a level that is not in the tree yet.");
      }
      Starter.GetParent()?.RemoveChild(Starter);
      _startsSession = true;
    }

    public override void _EnterTree() {
      AddToGroup(Group);
    }

    public override void _Ready() {
      NicknameText.MaxLength = RuntimePlayer.MaxNicknameLength;
      NicknameText.Text = LoadNickname();
      RoomText.TextChanged += KeepLettersAndDigits;
      StatusText.Text = _shutdownStatus ?? "";
      _shutdownStatus = null;
      SetOpen(true);
    }

    public override void _ExitTree() {
      _startCancellation?.Cancel();
      _disconnectListener?.Dispose();
      _disconnectListener = null;
      if (_startsSession) {
        var runner = QuantumRunner.Default;
        if (runner != null && runner.State != SessionRunner.SessionState.Shutdown) {
          runner.Shutdown();
        }
        // The starter taken out of the level is not freed with it.
        Starter.QueueFree();
      }
    }

    public override void _Process(double delta) {
      var runner = QuantumRunner.Default;
      if (runner != _shownRunner) {
        // A session started (close the panel, as the sample does after its start) or ended (open it).
        _shownRunner = runner;
        SetOpen(runner == null);
      }
      if (!IsOpen) {
        return;
      }
      // Directly opened, the level's starter starts the session: the menu cannot start another one.
      var busy = !_startsSession || _startCancellation != null || runner != null || _leaving;
      StartGroup.Visible = !busy;
      DisconnectGroup.Visible = busy;
      RoomText.Editable = !busy;
      NicknameText.Editable = !busy;
      if (!_startsSession && !_leaving) {
        StatusText.Text = runner == null ? "Starting game session..." : "";
      }
    }

    public override void _UnhandledInput(InputEvent @event) {
      if (@event is InputEventKey { Pressed: true, Echo: false } key && key.PhysicalKeycode is Key.Escape or Key.Enter) {
        TogglePanelVisibility();
        GetViewport().SetInputAsHandled();
      }
    }

    /// <summary>Opens or closes the panel; the panel stays open while no session runs. Connected to the corner button.</summary>
    public void TogglePanelVisibility() {
      if (IsOpen && QuantumRunner.Default == null) {
        return;
      }
      SetOpen(!IsOpen);
    }

    /// <summary>Joins or creates a room of this game and starts the session in it. Connected to Play Online.</summary>
    public void StartOnline() {
      _ = StartGameAsync(online: true);
    }

    /// <summary>Starts a local session. Connected to Play Offline.</summary>
    public void StartOffline() {
      _ = StartGameAsync(online: false);
    }

    /// <summary>Ends the session (or its start) and reloads the level. Connected to Disconnect.</summary>
    public void DisconnectClicked() {
      _ = LeaveAsync(toMainMenu: false);
    }

    /// <summary>Ends the session (or its start) and opens the main menu. Connected to Back to Menu.</summary>
    public void BackToMenu() {
      _ = LeaveAsync(toMainMenu: true);
    }

    /// <summary>The start of the Play buttons (the sample's <c>StartGame</c>); never throws.</summary>
    async Task StartGameAsync(bool online) {
      if (!_startsSession || _startCancellation != null || _leaving || QuantumRunner.Default != null) {
        return;
      }
      using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(AsyncConfig.Global.CancellationToken);
      _startCancellation = cancellation;
      try {
        var nickname = RuntimePlayer.CutNickname(NicknameText.Text.Trim());
        SaveNickname(nickname);
        if (Starter.Players.Length == 0) {
          throw new InvalidOperationException($"The level's {nameof(QuantumSessionStarter)} has no player.");
        }
        var player = Starter.Players[0];
        player.PlayerNickname = nickname;
        var arguments = new SessionRunner.Arguments {
          DeltaTimeType = Starter.DeltaTimeType,
          RecordingFlags = Starter.RecordingFlags,
          CancellationToken = cancellation.Token,
        };
        var runtimeConfig = RuntimeConfigOfLevel();
        var sessionConfig = QuantumSessionConfigs.WithDerivedValues(Starter.SessionConfig?.Config ?? new DeterministicSessionConfig());
        QuantumRunner runner;
        if (online) {
          runner = await StartOnlineAsync(arguments, runtimeConfig, sessionConfig, cancellation.Token);
        } else {
          arguments.InitForLocal(runtimeConfig, sessionConfig);
          arguments.PlayerCount = Quantum.Input.MAX_COUNT;
          StatusText.Text = "Starting game session...";
          runner = await QuantumRunner.StartGameAsync(arguments);
        }
        runner.Game.AddPlayer(0, player);
        StatusText.Text = "";
        _startCancellation = null;
      } catch (Exception e) {
        _startCancellation = null;
        // A failure inside the runner's update: end the session from the main thread's next drain, outside it.
        await Task.Yield();
        if (!cancellation.IsCancellationRequested) {
          Log.Warn($"{nameof(GameMenu)}: the session did not start: {e}");
          _shutdownStatus = $"Connection Failed: {e.Message}";
          await LeaveAsync(toMainMenu: false);
        }
      }
    }

    /// <summary>
    /// The sample's online start: matchmaking with this level's game mode, a check of the joined room's game mode, then
    /// the addon's online start. The client is serviced until the session runs, as <see cref="QuantumOnline"/> does.
    /// </summary>
    /// <exception cref="InvalidOperationException">The joined room is another game's.</exception>
    async Task<QuantumRunner> StartOnlineAsync(SessionRunner.Arguments arguments, RuntimeConfig runtimeConfig,
      DeterministicSessionConfig sessionConfig, CancellationToken cancellationToken) {
      var settings = Starter.ServerSettings
        ?? throw new InvalidOperationException($"The level's {nameof(QuantumSessionStarter)} has no {nameof(QuantumSessionStarter.ServerSettings)}.");
      var global = AsyncConfig.Global;
      var asyncConfig = new AsyncConfig {
        TaskFactory = global.TaskFactory,
        CreateServiceTask = global.CreateServiceTask,
        ServiceIntervalMs = global.ServiceIntervalMs,
        OperationTimeoutSec = global.OperationTimeoutSec,
        CancellationToken = cancellationToken,
      };
      var clientId = Guid.NewGuid().ToString();
      var room = RoomText.Text;
      _client = new RealtimeClient();
      StatusText.Text = "Connecting to a room...";
      await MatchmakingExtensions.ConnectToRoomAsync(new MatchmakingArguments {
        PhotonSettings = settings.CreateAppSettings(),
        PluginName = QuantumOnline.PluginName,
        MaxPlayers = Quantum.Input.MAX_COUNT,
        RoomName = string.IsNullOrEmpty(room) ? null : room,
        UserId = QuantumOnline.GetUserId(clientId),   // the client id is a secret: the room sees every UserId
        PlayerTtlInSeconds = settings.PlayerTtlInSeconds,
        EmptyRoomTtlInSeconds = settings.EmptyRoomTtlInSeconds,
        EnableCrc = settings.EnableCrc,
        CustomProperties = new PhotonHashtable { [GameModeProperty] = GameModeIdentifier },
        CustomLobbyProperties = new[] { GameModeProperty },
        AsyncConfig = asyncConfig,
        NetworkClient = _client,
      });
      var roomGameMode = _client.CurrentRoom.CustomProperties[GameModeProperty] as string;
      if (roomGameMode != GameModeIdentifier) {
        throw new InvalidOperationException($"Trying to connect to a room with game mode {roomGameMode} while being in the {GameModeIdentifier} scene.");
      }
      _disconnectListener = _client.CallbackMessage.ListenManual<OnDisconnectedMsg>(OnDisconnected);
      using var service = new ConnectionServiceScope(_client, asyncConfig);
      arguments.InitForMultiplayer(runtimeConfig, sessionConfig, _client, clientId);
      StatusText.Text = "Starting game session...";
      return await QuantumRunner.StartGameAsync(arguments);
    }

    /// <summary>A copy of the starter's runtime config with the level's map, as the starter makes it.</summary>
    RuntimeConfig RuntimeConfigOfLevel() {
      var serializer = new QuantumStandardJsonSerializer();
      var runtimeConfig = serializer.ConfigFromByteArray<RuntimeConfig>(serializer.ConfigToByteArray(Starter.RuntimeConfig));
      if (Starter.Map != null) {
        runtimeConfig.Map = new AssetRef<Map>(new AssetGuid(Starter.Map.MapGuid));
      }
      return runtimeConfig;
    }

    /// <summary>
    /// The sample's <c>Disconnect</c>: cancels a pending start, shuts the session down, disconnects, then reloads the
    /// level for the menu or opens the main menu. Never throws.
    /// </summary>
    async Task LeaveAsync(bool toMainMenu) {
      if (_leaving) {
        return;
      }
      _leaving = true;
      _startCancellation?.Cancel();
      StatusText.Text = "Disconnecting...";
      _disconnectListener?.Dispose();
      _disconnectListener = null;
      try {
        var runner = QuantumRunner.Default;
        if (runner != null && runner.State != SessionRunner.SessionState.Shutdown) {
          await runner.ShutdownAsync();
        }
        if (_client is { IsConnected: true }) {
          await _client.DisconnectAsync();
        }
      } catch (Exception e) {
        Log.Exception($"{nameof(GameMenu)}: leaving the session failed", e);
      }
      _client = null;
      var level = Owner ?? this;
      if (toMainMenu) {
        Scenes.OpenMainMenu(level);
      } else {
        Scenes.OpenLevel(level, level.SceneFilePath, fromMenu: true);
      }
    }

    /// <summary>The connection was lost (the sample's <c>OnDisconnectMessage</c>): reloads the level with the cause.</summary>
    void OnDisconnected(OnDisconnectedMsg message) {
      _shutdownStatus = $"Shutdown: {message.cause}";
      Log.Warn($"{nameof(GameMenu)}: {_shutdownStatus}");
      _ = LeaveAsync(toMainMenu: false);
    }

    void SetOpen(bool open) {
      Panel.Visible = open;
      Godot.Input.MouseMode = open ? Godot.Input.MouseModeEnum.Visible : Godot.Input.MouseModeEnum.Captured;
    }

    /// <summary>The room field takes letters and digits only, as the sample's alphanumeric field.</summary>
    void KeepLettersAndDigits(string text) {
      var kept = new string(text.Where(char.IsLetterOrDigit).ToArray());
      if (kept != text) {
        var caret = RoomText.CaretColumn - (text.Length - kept.Length);
        RoomText.Text = kept;
        RoomText.CaretColumn = Math.Max(0, caret);
      }
    }

    /// <summary>The saved nickname, or a new random one (the sample's "Player" and five digits).</summary>
    static string LoadNickname() {
      var settings = new ConfigFile();
      var nickname = settings.Load(SettingsPath) == Error.Ok ? settings.GetValue("player", "name", "").AsString() : "";
      nickname = RuntimePlayer.CutNickname(nickname);
      return string.IsNullOrWhiteSpace(nickname) ? "Player" + Random.Shared.Next(10000, 100000) : nickname;
    }

    static void SaveNickname(string nickname) {
      var settings = new ConfigFile();
      settings.SetValue("player", "name", nickname);
      var error = settings.Save(SettingsPath);
      if (error != Error.Ok) {
        Log.Warn($"{nameof(GameMenu)}: the nickname was not saved to {SettingsPath}: {error}");
      }
    }
  }
}
