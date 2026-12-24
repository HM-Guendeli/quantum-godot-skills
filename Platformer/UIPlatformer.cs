namespace Starter.Platformer {
  using Godot;
  using Quantum;

  /// <summary>
  /// The Platformer's on-screen text (the Unity sample's <c>UIPlatformer</c>): the local player's coins, what to do next
  /// (collect <c>MinCoinsToWin</c> coins, then run to the flag) and the winner of the round, whose nickname is cut as
  /// every nickname shown is (<see cref="RuntimePlayer.CutNickname"/>). Hidden while the local player has no character.
  /// The <see cref="Canvas"/> is a <see cref="UICanvas"/>, laid out for 1920×1080. Reads the predicted frame of the
  /// default runner. Main thread.
  /// </summary>
  public partial class UIPlatformer : CanvasLayer {
    /// <summary>The root of the texts, laid out for <see cref="UICanvas.ReferenceResolution"/>.</summary>
    [Export] public Control Canvas;

    /// <summary>"Collect 10 COINS" or "Run to the TOP!".</summary>
    [Export] public Label Instructions;

    /// <summary>The coin count.</summary>
    [Export] public Label CoinsCount;

    /// <summary>The winner's nickname once someone reached the flag with enough coins.</summary>
    [Export] public Label WinnerText;

    int _lastCoins = -1;
    PlayerRef _winner;

    public override void _Ready() {
      Canvas.Visible = false;
    }

    public override void _Process(double delta) {
      var game = QuantumRunner.Default?.Game;
      var frame = game?.Frames.Predicted;
      var localPlayer = frame == null ? EntityRef.None : LocalPlayerEntity(game, frame);
      if (localPlayer == EntityRef.None) {
        Canvas.Visible = false;
        _lastCoins = -1;
        return;
      }

      var gameplay = frame.GetSingleton<PlatformerGameplay>();
      if (_winner != gameplay.Winner) {
        _winner = gameplay.Winner;
        var winnerData = frame.GetPlayerData(_winner);
        WinnerText.Text = winnerData != null ? $"We have a winner!\n{RuntimePlayer.CutNickname(winnerData.PlayerNickname)}" : string.Empty;
      }

      var player = frame.Get<PlatformerPlayer>(localPlayer);
      if (_lastCoins == player.CollectedCoins) {
        return;
      }
      Canvas.Visible = true;
      _lastCoins = player.CollectedCoins;
      CoinsCount.Text = $"×{_lastCoins}";
      Instructions.Text = _lastCoins >= gameplay.MinCoinsToWin ? "Run to the TOP!" : $"Collect {gameplay.MinCoinsToWin} COINS";
    }

    /// <summary>The character of a player of this machine, or <see cref="EntityRef.None"/>.</summary>
    static EntityRef LocalPlayerEntity(QuantumGame game, Frame frame) {
      foreach (var pair in frame.GetComponentIterator<PlayerLink>()) {
        if (game.PlayerIsLocal(pair.Component.PlayerRef) && frame.Has<PlatformerPlayer>(pair.Entity)) {
          return pair.Entity;
        }
      }
      return EntityRef.None;
    }
  }
}
