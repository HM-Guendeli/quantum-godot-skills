namespace SkillsArena;

using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// Plays <c>Arena/Scenes/Arena.tscn</c> and checks the UI: the choice of the character, the HUD, the UI over the dummies,
/// messages, tooltips, the skill management zone and the touch controls.
/// <code>godot --headless --path . res://Arena/Checks/UICheck.tscn</code>
/// The exit code is 0 when everything passed. With a window, <c>-- --shots=&lt;folder&gt;</c> saves pictures.
/// </summary>
public partial class UICheck : Node {
  const string Examples = "res://Arena/Examples";
  static readonly Vector3 BeforeDummy = new(0, 0, 6.6f);
  static readonly Vector3 Zone = new(-8, 0, -8);
  static readonly Vector3 LavaVent = new(10, 0, -10);

  int _errors;
  string _shotFolder;
  ViewContext _context;
  GameUI _ui;
  Starter.GameMenu _menu;

  Frame Frame => _context.PredictedFrame;
  EntityRef Player => _context.LocalPlayerEntity;

  public override async void _Ready() {
    _shotFolder = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots=", StringComparison.Ordinal))?["--shots=".Length..];
    try {
      await Play();
    } catch (Exception e) {
      Check(false, e.ToString());
    }
    GD.Print($"UICheck: {_errors} errors");
    GetTree().Quit(_errors == 0 ? 0 : 1);
  }

  async Task Play() {
    var level = GD.Load<PackedScene>(Starter.Scenes.Games["arena"]).Instantiate<Node3D>();
    _menu = level.GetNode<Starter.GameMenu>("GameMenu");
    _menu.TakeOverSessionStart();
    AddChild(level);
    _context = ViewContext.Find(this);
    _ui = level.GetNode<GameUI>("ArenaPlayer/GameUI");
    // The mouse of this computer must not turn the camera or press anything.
    _context.PlayerInput.LookSensitivity = default;

    await Menu();
    await Hud();
    await Fight();
    await Casts();
    await Messages();
    await Tooltips();
    await Management();
    await Touch();
    await Death();
  }

  async Task Menu() {
    await Wait(0.5f);
    Check(!_ui.Root.Visible, "the HUD is hidden before the game starts");
    var characters = _menu.GetNode<MenuCharacters>("Canvas/Panel/Characters");
    Check(characters.Visible, "the menu shows the characters");
    // Not a click: it would change the saved choice of this computer's user.
    characters.Select(1);
    await Shot("menu");
    _menu.StartOffline();
    Check(await Until(() => _context.LocalPlayerView != null, 15), "the player has a character");
    Check(_context.LocalPlayerView.Root.Name.ToString().Contains("Skeleton", StringComparison.Ordinal), $"it is the selected one: {_context.LocalPlayerView.Root.Name}");
  }

  async Task Hud() {
    await Wait(0.6f);
    Check(_ui.Root.Visible, "the HUD is visible");
    var bar = _ui.SkillBar;
    Check(bar.SkillCount > 0 && bar.SkillSlots.Count(s => s.Visible) == bar.SkillCount, $"{bar.SkillCount} skills");
    Check(bar.StanceSlots.Count(s => s.Visible) == 2, "2 stances");
    Check(bar.SkillSlots.Concat(bar.StanceSlots).All(s => s.Icon.Texture != null), "all have icons");
    Check(bar.SkillSlots[0].Key.Text == "1" && bar.StanceSlots.All(s => s.Key.Text.Length == 1), $"keys 1, {string.Join(", ", bar.StanceSlots.Select(s => s.Key.Text))}");
    var frame = _ui.PlayerFrame;
    Check(frame.Avatar.Texture != null && frame.Nickname.Text.Length > 0, $"portrait and name: {frame.Nickname.Text}");
    Check(frame.HealthText.Text.Contains(" / ") && frame.EnergyText.Text.Contains(" / "), $"health {frame.HealthText.Text}, energy {frame.EnergyText.Text}");
    Check(_ui.Controls.Keyboard.Visible, "the keys are listed");
    await Shot("hud");
    Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = true });
    await Wait(0.1f);
    Check(bar.SkillSlots[0].Key.Text == "RT" && _ui.Controls.Gamepad.Visible, "a gamepad changes the names of the keys");
    await Shot("gamepad");
    Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F13, Pressed = true });
    await Wait(0.1f);
    Check(bar.SkillSlots[0].Key.Text == "1", "a key changes them back");
  }

  async Task Fight() {
    Teleport(BeforeDummy);
    await Wait(0.3f);
    var dummies = VfxBehaviour.Find<EntityUI>(GetTree().Root).Where(e => !IsPlayer(e)).ToList();
    Check(dummies.Count > 0 && dummies.All(d => d.Quad.Visible && d.Bars.Visible && d.HealthText.Text.Contains(" / ")), $"{dummies.Count} dummies show their health");
    var own = VfxBehaviour.Find<EntityUI>(GetTree().Root).Single(IsPlayer);
    Check(!own.Bars.Visible, "the player's character does not");

    _context.PlayerInput.RequestSkill(0);
    Check(await Until(() => dummies.Exists(d => d.FloatingTexts.Any(t => t.IsPlaying)), 2), "a hit shows its damage");
    Check(_ui.SkillBar.SkillSlots[0].Cooldown.Visible, "the skill cools down");
    await Wait(0.12f);
    await Shot("hit");

    var text = dummies.SelectMany(d => d.FloatingTexts).First(t => t.IsPlaying);
    text.Cancel(Colors.Gray);
    await Wait(0.05f);
    await Shot("canceled");
    Check(await Until(() => !text.IsPlaying, 0.5f), "a canceled number disappears");
  }

  async Task Casts() {
    foreach (var skill in new[] { "03-Auras/03.01-IronSkin/IronSkin", "03-Auras/03.03-Blight/Blight" }) {
      var config = await Learn(skill);
      await Until(() => IsReady(config), 5);
      _context.Game.AddCommand(new ActivateSkillCommand { Skill = Find(config), Position = GodotSpace.ToQuantum(BeforeDummy + new Vector3(0, 0, 2)) });
      await Wait(0.7f + config.ActivationTime.AsFloat);
    }
    var auras = _ui.PlayerFrame.AuraRow.GetChildren().OfType<UIAuraIcon>().Where(a => a.Visible).ToList();
    Check(auras.Count > 0 && auras.All(a => a.Icon.Texture != null), $"the player's auras: {string.Join(", ", auras.Select(a => a.Tooltip.Title))}");
    var others = VfxBehaviour.Find<EntityUI>(GetTree().Root).Where(e => !IsPlayer(e)).SelectMany(e => e.AuraRow.GetChildren().OfType<UIAuraIcon>()).Count(a => a.Visible);
    Check(others > 0, $"{others} auras on the dummies");
    await Shot("auras");

    var cast = await Learn("02-Skills/02.01-Firebomb/Firebomb");
    if (cast.ActivationTime <= 0) {
      cast = await Learn("02-Skills/02.08-Volley/Volley");
    }
    await Until(() => IsReady(cast), 5);
    Activate(cast);
    Check(await Until(() => _ui.CastBar.Visible, 1) && _ui.CastBar.Label.Text == cast.DisplayName, $"the cast bar shows {_ui.CastBar.Label.Text}");
    await Wait(cast.ActivationTime.AsFloat * 0.6f);
    await Shot("cast");
    Check(await Until(() => _ui.CastBar.Fill.Texture == _ui.CastBar.SuccessSprite, 3), "it shows the success");
    await Shot("cast-success");
    Check(await Until(() => !_ui.CastBar.Visible, 3), "and disappears");
    Check(await Until(() => IsReady(cast), 25), $"{cast.DisplayName} is ready again");
    Activate(cast);
    await Until(() => _ui.CastBar.Visible, 1);
    await Wait(0.2f);
    Check(_context.PlayerInput.TryCancel(), "it can be canceled");
    Check(await Until(() => _ui.CastBar.Label.Text == "Canceled", 1), "the cast bar shows that");
    await Shot("cast-canceled");
  }

  async Task Messages() {
    await Until(() => _ui.Message.SelfModulate.A == 0, 3);
    bool IsGlobalCooldown() => _ui.SkillBar.SkillSlots[1].Dim.Visible;
    await Until(() => !_ui.SkillBar.SkillSlots[0].Cooldown.Visible && !IsGlobalCooldown(), 5);
    _ui.SkillBar.SkillClicked(0);
    await Until(() => _ui.SkillBar.SkillSlots[0].Cooldown.Visible, 1);
    // The global cooldown has no message, and the simulation keeps a skill that is pressed shortly before it is ready.
    await Until(() => !IsGlobalCooldown(), 1);
    _ui.SkillBar.SkillClicked(0);
    await Wait(0.1f);
    Check(_ui.Message.SelfModulate.A > 0 && _ui.Message.GetThemeColor("font_color").A == 1 && _ui.Message.Text.Length > 0, $"a skill that fails says why: {_ui.Message.Text}");
    await Shot("message");
  }

  async Task Tooltips() {
    Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible;
    var slot = _ui.SkillBar.SkillSlots[0];
    MoveMouse(slot);
    Check(await Until(() => UITooltip.Instance.IsShown && UITooltip.Instance.Panel.Modulate.A >= 1, 1), $"the tooltip of {UITooltip.Instance.Title.Text}");
    await Shot("tooltip");
    GetViewport().PushInput(new InputEventMouseMotion { Position = new Vector2(400, 300), GlobalPosition = new Vector2(400, 300) });
    Check(await Until(() => UITooltip.Instance.Panel.Modulate.A <= 0, 1), "it disappears");
    Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Captured;
  }

  async Task Management() {
    Teleport(Zone + new Vector3(0, 0, -3));
    await Wait(1);
    await Shot("zone-outside");
    Teleport(Zone);
    Check(await Until(() => _ui.SkillManagement.IsEditing, 1), "the zone lets the player change the skills");
    await Wait(0.4f);
    Check(_ui.SkillManagement.EditHint.Visible && !_ui.SkillBar.StanceRow.Visible && _ui.SkillManagement.Blur.Visible, "with a hint and a blur");
    await Shot("zone");
    await Click(_ui.SkillBar.SkillSlots[0]);
    Check(_ui.SkillPicker.IsOpen, "a click on a skill opens the picker");
    await Wait(0.3f);
    await Shot("picker");
    var config = Load("02-Skills/02.03-Dash/Dash");
    await Click(_ui.SkillPicker.FindOption(config.Guid));
    Check(!_ui.SkillPicker.IsOpen && await Until(() => Find(config).IsValid, 1), "a click on another skill replaces it");
    await Until(() => _ui.SkillBar.SkillSlots[0].Tooltip.Title == config.DisplayName, 1);
    Check(_ui.SkillBar.SkillSlots[0].Tooltip.Title == config.DisplayName, $"the slot shows {_ui.SkillBar.SkillSlots[0].Tooltip.Title}");
    await Click(_ui.SkillManagement.DoneButton);
    Check(await Until(() => !_ui.SkillManagement.IsEditing && !_ui.SkillManagement.Blur.Visible, 1), "Done ends it");
    _menu.TogglePanelVisibility();
    await Wait(0.4f);
    Check(!_ui.Root.Visible && _ui.MenuBlur.Visible, "the menu hides the HUD");
    await Shot("menu-in-game");
    _menu.TogglePanelVisibility();
    await Wait(0.4f);
  }

  async Task Touch() {
    Teleport(new Vector3(0, 0, 0));
    var input = _context.PlayerInput;
    input.IsTouch = true;
    await Wait(0.3f);
    var controls = _ui.TouchControls;
    Check(controls.Visible && !_ui.Controls.Keyboard.Visible, "a touch screen has touch controls");
    var stick = Center(controls.Knob);
    var look = Center(controls.LookArea);
    var start = _context.LocalPlayerTransform.GlobalPosition;
    var yaw = input.LookRotation.Y;
    SendTouch(1, stick, true);
    SendDrag(1, stick + new Vector2(0, -200), new Vector2(0, -200));
    SendTouch(2, look, true);
    SendDrag(2, look + new Vector2(50, 0), new Vector2(50, 0));
    SendTouch(3, Center(controls.JumpButton), true);
    await Wait(0.1f);
    Check(input.TouchMove.Y > 0.9f && input.TouchJump, $"stick {input.TouchMove} and jump work together");
    Check(!Mathf.IsEqualApprox(yaw, input.LookRotation.Y), "another finger turns the camera");
    await Wait(0.3f);
    await Shot("touch");
    foreach (var finger in new[] { 1, 2, 3 }) {
      SendTouch(finger, stick, false);
    }
    await Wait(0.1f);
    Check(input.TouchMove == Vector2.Zero && !input.TouchJump, "they stop");
    Check(start.DistanceTo(_context.LocalPlayerTransform.GlobalPosition) > 0.5f, "the character moved");
    input.IsTouch = false;
  }

  async Task Death() {
    SetHealth(12);
    Teleport(LavaVent);
    var own = VfxBehaviour.Find<EntityUI>(GetTree().Root).Single(IsPlayer);
    Check(await Until(() => _ui.HitIndicator.Visible && own.FloatingTexts.Any(t => t.IsPlaying), 5), "damage colors the window and shows a number");
    await Shot("damage");
    Check(await Until(() => _ui.Respawn.Visible, 15), "the dead player waits for the respawn");
    Check(!_ui.SkillBar.SkillRow.Visible, "without the skill bar");
    await Wait(0.2f);
    Check(_ui.RespawnText.Text.StartsWith("Respawning in ", StringComparison.Ordinal), _ui.RespawnText.Text);
    await Shot("respawn");
    Check(await Until(() => !_ui.Respawn.Visible && _ui.SkillBar.SkillRow.Visible, 15), "the player is back");
  }

  bool IsPlayer(EntityUI ui) => ui.GetParent() == _context.LocalPlayerTransform;

  // Safe only offline, where the verified frame is this machine's alone.
  unsafe void Teleport(Vector3 position) {
    var frame = _context.Game.Frames.Verified;
    frame.Unsafe.GetPointer<Quantum.Transform3D>(Player)->Teleport(frame, GodotSpace.ToQuantum(position + Vector3.Up * 0.1f));
  }

  unsafe void SetHealth(int health) {
    _context.Game.Frames.Verified.Unsafe.GetPointer<Attributes>(Player)->CurrentHealth = health;
  }

  SkillConfig Load(string path) => Frame.FindAsset<SkillConfig>(new AssetGuid(GD.Load($"{Examples}/{path}-Skill.tres").Get("Guid").AsInt64()));

  /// <summary>Puts the skill in the third slot, if the player does not have it.</summary>
  async Task<SkillConfig> Learn(string path) {
    var config = Load(path);
    if (!Find(config).IsValid) {
      var active = Frame.ResolveList(Frame.Get<Quantum.Skills>(Player).Active);
      _context.Game.AddCommand(new ReplaceSkillCommand { Skill = active[PlayerInput.FindSkillIndex(active, 2, isStance: false)].Reference, Config = config });
      Check(await Until(() => Find(config).IsValid, 1), $"the character gets {config.DisplayName}");
      await Wait(0.1f);
    }
    return config;
  }

  SkillRef Find(SkillConfig config) {
    foreach (var skill in Frame.ResolveList(Frame.Get<Quantum.Skills>(Player).Active)) {
      if (skill.Config.Id == config.Guid) {
        return skill.Reference;
      }
    }
    return default;
  }

  unsafe bool IsReady(SkillConfig config) =>
    Frame.Unsafe.GetPointer<Quantum.Skills>(Player)->CanActivateSkill(Frame, Find(config), true) == SkillResult.Success;

  void Activate(SkillConfig config) =>
    _context.Game.AddCommand(new ActivateSkillCommand { Skill = Find(config), Position = GodotSpace.ToQuantum(BeforeDummy + new Vector3(0, 0, 2)) });

  static Vector2 Center(Control control) => control.GetGlobalTransformWithCanvas() * (control.Size / 2);

  void MoveMouse(Control control) => GetViewport().PushInput(new InputEventMouseMotion { Position = Center(control), GlobalPosition = Center(control) });

  async Task Click(Control control) {
    MoveMouse(control);
    await Wait(0.05f);
    foreach (var pressed in new[] { true, false }) {
      GetViewport().PushInput(new InputEventMouseButton {
        Position = Center(control), GlobalPosition = Center(control), ButtonIndex = MouseButton.Left, Pressed = pressed, ButtonMask = pressed ? MouseButtonMask.Left : 0,
      });
    }
    await Wait(0.05f);
  }

  void SendTouch(int finger, Vector2 position, bool pressed) => GetViewport().PushInput(new InputEventScreenTouch { Index = finger, Position = position, Pressed = pressed });

  void SendDrag(int finger, Vector2 position, Vector2 relative) => GetViewport().PushInput(new InputEventScreenDrag { Index = finger, Position = position, Relative = relative });

  async Task Shot(string name) {
    if (_shotFolder != null) {
      await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
      GetViewport().GetTexture().GetImage().SavePng($"{_shotFolder}/{name}.png");
    }
  }

  async Task Wait(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

  async Task<bool> Until(Func<bool> condition, float seconds) {
    var end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
    while (!condition()) {
      if (Time.GetTicksMsec() > end) {
        return false;
      }
      await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    return true;
  }

  void Check(bool passed, string what) {
    GD.Print($"{(passed ? "ok    " : "FAILED")} {what}");
    _errors += passed ? 0 : 1;
  }
}
