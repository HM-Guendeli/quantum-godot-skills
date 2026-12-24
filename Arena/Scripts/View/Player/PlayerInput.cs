namespace SkillsArena;

using System;
using Godot;
using Photon.Deterministic;
using Quantum;
using Quantum.Addons.Skills;
using Quantum.Collections;
using Starter;

/// <summary>
/// Collects the local player's input and passes it to Quantum. Bindings: <see cref="ArenaActions"/>. A skill is sent as
/// the <c>UseSkill</c> of the input; a skill that needs a position first goes through <see cref="PlayerAiming"/>.
/// <para>
/// Godot's right-handed world shows Unity's level mirrored on x (see <see cref="Starter.PlayerInput"/>), so the x move
/// and the yaw are negated: the right key moves to the right of the screen.
/// </para>
/// Main thread.
/// </summary>
public unsafe partial class PlayerInput : Node {
  const float MouseWheelZoom = 1;

  [Export] public ViewContext Context;

  /// <summary>Degrees per pixel of mouse motion (x: yaw, y: pitch).</summary>
  [Export] public Vector2 LookSensitivity = new(0.15f, 0.15f);

  /// <summary>Degrees per second at full stick (x: pitch, y: yaw).</summary>
  [Export] public Vector2 StickSensitivity = new(120, 180);

  /// <summary>Meters per second.</summary>
  [Export] public float GamepadZoom = 6;
  [Export] public float InitialPitch = 30;

  /// <summary>The largest mouse motion of one frame, in pixels.</summary>
  [Export] public float MaxLookDelta = 200;

  /// <summary>Degrees per pixel of a finger's motion (x: yaw, y: pitch).</summary>
  [Export] public Vector2 TouchSensitivity = new(0.2f, 0.25f);

  Quantum.Input _input;
  Vector2 _lookRotation;
  Vector2 _mouseMotion;
  Vector2 _touchLook;
  float _wheel;
  ulong _lastFrame = ulong.MaxValue;
  bool _resetInput;
  bool _blockSkills;
  int _pendingSkill = -1;
  int _requestedSkill = -1;
  int _requestedStance = -1;
  readonly string[] _stanceKeys = new string[ArenaActions.Stances.Length];
  GameMenu _menu;
  IDisposable _pollSubscription;

  /// <summary>Degrees: x the pitch, y the yaw of the Godot world.</summary>
  public Vector2 LookRotation => _lookRotation;

  /// <summary>Whether the last input came from a gamepad.</summary>
  public bool IsGamepad { get; private set; }

  /// <summary>Whether the player uses a touch screen.</summary>
  public bool IsTouch { get; internal set; } = OS.HasFeature("mobile") && DisplayServer.IsTouchscreenAvailable();

  /// <summary>The stick of the <see cref="UITouchControls"/>: x to the right, y forward.</summary>
  public Vector2 TouchMove { get; set; }
  public bool TouchJump { get; set; }

  /// <summary>Whether a menu takes the input.</summary>
  public bool IsBlocked => _menu is { IsOpen: true };

  public override void _EnterTree() {
    ArenaActions.Register();
    _pollSubscription = QuantumCallback.SubscribeManual<CallbackPollInput>(PollInput);
  }

  public override void _ExitTree() {
    _pollSubscription?.Dispose();
    _pollSubscription = null;
  }

  public override void _Ready() {
    _menu = GetTree().GetFirstNodeInGroup(GameMenu.Group) as GameMenu;
    Reset();
  }

  public override void _Process(double delta) {
    Accumulate();
  }

  public override void _Input(InputEvent @event) {
    if (@event is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > 0.5f or < -0.5f }) {
      IsGamepad = true;
    } else if (@event is InputEventKey or InputEventMouseButton or InputEventMouseMotion) {
      IsGamepad = false;
    }
    // Escape cancels what the player is doing before it opens the menu.
    if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape } && !IsBlocked && TryCancel()) {
      GetViewport().SetInputAsHandled();
    } else if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Enter or Key.KpEnter } && !IsBlocked) {
      ToggleMouse();
      GetViewport().SetInputAsHandled();
    } else if (@event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start } && (IsBlocked || !TryCancel())) {
      _menu?.TogglePanelVisibility();
      GetViewport().SetInputAsHandled();
    }
  }

  /// <summary>Frees the mouse for the skill bar and its tooltips, or gives it back to the camera.</summary>
  void ToggleMouse() {
    if (Context.PlayerAiming is not { IsAiming: true }) {
      Godot.Input.MouseMode = Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured
        ? Godot.Input.MouseModeEnum.Visible : Godot.Input.MouseModeEnum.Captured;
    }
  }

  public override void _UnhandledInput(InputEvent @event) {
    if (IsBlocked || Godot.Input.MouseMode != Godot.Input.MouseModeEnum.Captured) {
      return;
    }
    if (@event is InputEventMouseMotion motion) {
      _mouseMotion += motion.Relative;
    } else if (@event is InputEventMouseButton { Pressed: true } button) {
      _wheel += button.ButtonIndex switch {
        MouseButton.WheelUp => MouseWheelZoom,
        MouseButton.WheelDown => -MouseWheelZoom,
        _ => 0,
      };
    }
  }

  /// <summary>Uses the skill in a slot of the skill bar, as its key does.</summary>
  public void RequestSkill(int slot) {
    if (!TryBeginAim(slot)) {
      _requestedSkill = slot;
    }
  }

  public void RequestStance(int stance) {
    _requestedStance = stance;
  }

  /// <summary>Stops aiming, or the skill that the player winds up or channels. Returns false if there was nothing to cancel.</summary>
  public bool TryCancel() {
    if (Context.PlayerAiming is { IsAiming: true } aiming) {
      aiming.Cancel();
      return true;
    }
    var frame = Context.PredictedFrame;
    if (frame == null || !SkillCast.TryGet(frame, Context.LocalPlayerEntity, out var cast)) {
      return false;
    }
    Context.Game.AddCommand(new DeactivateSkillCommand { Skill = cast.Skill });
    return true;
  }

  public bool IsSkillPressed(int slot) => !IsBlocked && slot >= 0 && slot < ArenaActions.SkillCount && IsPressed(ArenaActions.Skills[slot]);

  /// <summary>Turns the camera by the motion of a finger in pixels.</summary>
  public void AddLookDelta(Vector2 delta) => _touchLook += delta;

  /// <summary>The key of a slot of the skill bar, or an empty text.</summary>
  public string GetSkillLabel(int slot) =>
    IsTouch || slot >= ArenaActions.SkillCount ? "" : IsGamepad ? ButtonLabel(ArenaActions.Skills[slot]) : $"{(slot + 1) % 10}";

  /// <summary>The key of a stance, or an empty text.</summary>
  public string GetStanceLabel(int stance) =>
    IsTouch || stance >= ArenaActions.Stances.Length ? "" : IsGamepad ? ButtonLabel(ArenaActions.Stances[stance]) : _stanceKeys[stance] ??= KeyLabel(ArenaActions.Stances[stance]);

  /// <summary>The key on the player's own keyboard.</summary>
  static string KeyLabel(StringName action) {
    foreach (var @event in InputMap.ActionGetEvents(action)) {
      if (@event is InputEventKey key) {
        var label = DisplayServer.GetName() == "headless" ? Key.None : DisplayServer.KeyboardGetLabelFromPhysical(key.PhysicalKeycode);
        return OS.GetKeycodeString(label == Key.None ? key.PhysicalKeycode : label);
      }
    }
    return "";
  }

  static string ButtonLabel(StringName action) {
    foreach (var @event in InputMap.ActionGetEvents(action)) {
      switch (@event) {
        case InputEventJoypadMotion { Axis: JoyAxis.TriggerRight }:
          return "RT";
        case InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft }:
          return "LT";
        case InputEventJoypadButton button:
          return button.ButtonIndex switch {
            JoyButton.LeftShoulder => "LB",
            JoyButton.RightShoulder => "RB",
            JoyButton.DpadLeft => "DL",
            JoyButton.DpadRight => "DR",
            JoyButton.DpadUp => "DU",
            JoyButton.DpadDown => "DD",
            _ => button.ButtonIndex.ToString(),
          };
      }
    }
    return "";
  }

  /// <summary>The zoom since the last call in meters, positive towards the character.</summary>
  public float ReadZoom(float deltaTime) {
    var zoom = _wheel;
    _wheel = 0;
    return IsBlocked ? 0 : zoom + Godot.Input.GetAxis(ArenaActions.ZoomOut, ArenaActions.ZoomIn) * GamepadZoom * deltaTime;
  }

  /// <summary>Forgets the input of the previous character.</summary>
  internal void Reset() {
    _input = default;
    _lookRotation = new Vector2(InitialPitch, 0);
    _mouseMotion = default;
    _pendingSkill = _requestedSkill = _requestedStance = -1;
  }

  /// <summary>Reads the devices once per rendered frame: in <see cref="_Process"/>, or earlier when Quantum polls first.</summary>
  void Accumulate() {
    var frame = Engine.GetProcessFrames();
    if (_lastFrame == frame) {
      return;
    }
    _lastFrame = frame;

    if (_resetInput) {
      _resetInput = false;
      _input = default;
    }
    if (IsBlocked) {
      Context.PlayerAiming?.Abort();
      _mouseMotion = default;
      _input.MoveDirection = default;
      return;
    }

    UpdateLook((float)GetProcessDeltaTime());
    var move = Godot.Input.GetVector(ArenaActions.MoveLeft, ArenaActions.MoveRight, ArenaActions.MoveBack, ArenaActions.MoveForward) + TouchMove;
    move = move.LimitLength();
    _input.MoveDirection = new FPVector2(FP.FromFloat_UNSAFE(-move.X), FP.FromFloat_UNSAFE(move.Y));
    _input.Jump |= IsPressed(ArenaActions.Jump) || TouchJump;
    _input.Strafe = IsPressed(ArenaActions.Strafe);

    if (Context.PlayerAiming is { IsAiming: true }) {
      _blockSkills = true;   // until the button that confirmed the position is released
      return;
    }
    if (_blockSkills) {
      if (Array.Exists(ArenaActions.Skills, IsPressed)) {
        return;
      }
      _blockSkills = false;
    }
    var skill = Array.FindIndex(ArenaActions.Skills, IsJustPressed);
    if (skill >= 0 && !TryBeginAim(skill)) {
      _pendingSkill = skill;
    }
    var stance = Array.FindIndex(ArenaActions.Stances, IsJustPressed);
    if (stance >= 0) {
      _requestedStance = stance;
    }
  }

  void UpdateLook(float deltaTime) {
    var mouse = _mouseMotion.LimitLength(MaxLookDelta);
    _mouseMotion = default;
    // y points down on the mouse and the stick: down raises the pitch. Right is a lower yaw in the mirrored world.
    var look = _lookRotation + new Vector2(mouse.Y * LookSensitivity.Y, -mouse.X * LookSensitivity.X);
    var stick = Godot.Input.GetVector(ArenaActions.LookLeft, ArenaActions.LookRight, ArenaActions.LookUp, ArenaActions.LookDown);
    look += new Vector2(stick.Y * StickSensitivity.X, -stick.X * StickSensitivity.Y) * deltaTime;
    look += new Vector2(_touchLook.Y * TouchSensitivity.Y, -_touchLook.X * TouchSensitivity.X);
    _touchLook = default;
    var maxPitch = ArenaMovement.MaxPitch.AsFloat;
    _lookRotation = new Vector2(Mathf.Clamp(look.X, -maxPitch, maxPitch), Mathf.Wrap(look.Y, -180, 180));
  }

  bool TryBeginAim(int slot) {
    if (Context.PlayerAiming is not { } aiming) {
      return false;
    }
    var skill = GetSkillRef(slot, isStance: false);
    return skill.IsValid && aiming.IsAimed(skill) && aiming.Begin(skill);
  }

  bool IsPressed(StringName action) => Godot.Input.IsActionPressed(action) && IsMouseAllowed(action);

  bool IsJustPressed(StringName action) => Godot.Input.IsActionJustPressed(action) && IsMouseAllowed(action);

  /// <summary>A click on the UI is not an attack, nor is a touch (which is a mouse button, too).</summary>
  bool IsMouseAllowed(StringName action) {
    return action != ArenaActions.Skills[0] && action != ArenaActions.Strafe
      || Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured
      || !Godot.Input.IsMouseButtonPressed(MouseButton.Left) && !Godot.Input.IsMouseButtonPressed(MouseButton.Right)
      || !IsTouch && GetViewport().GuiGetHoveredControl() == null;
  }

  void PollInput(CallbackPollInput callback) {
    var game = Context.Game;
    if (game == null || callback.Game != game) {
      return;
    }
    // Only for the character that this input controls, if several players play on this machine.
    var local = game.GetLocalPlayers().IndexOf(Context.LocalPlayer);
    if (local < 0 || callback.PlayerSlot != game.GetLocalPlayerSlots()[local]) {
      return;
    }
    Accumulate();
    _resetInput = true;

    var stance = GetSkillRef(_requestedStance, isStance: true);
    _input.LookRotation = new FPVector2(FP.FromFloat_UNSAFE(_lookRotation.X), FP.FromFloat_UNSAFE(_lookRotation.Y));
    _input.UseSkill = stance.IsValid ? stance : GetSkillRef(_pendingSkill >= 0 ? _pendingSkill : _requestedSkill, isStance: false);
    _pendingSkill = _requestedSkill = _requestedStance = -1;

    callback.SetInput(_input, DeterministicInputFlags.Repeatable);
  }

  SkillRef GetSkillRef(int slot, bool isStance) {
    var frame = Context.PredictedFrame;
    if (slot < 0 || frame == null || !frame.Unsafe.TryGetPointer(Context.LocalPlayerEntity, out Skills* skills)) {
      return default;
    }
    var active = frame.ResolveList(skills->Active);
    var index = FindSkillIndex(active, slot, isStance);
    return index >= 0 ? active[index].Reference : default;
  }

  /// <summary>The index of the skill in a slot of the skill bar, or of a stance; -1 if the slot is empty.</summary>
  public static int FindSkillIndex(QList<Skill> active, int slot, bool isStance) {
    for (var i = 0; i < active.Count; ++i) {
      var skill = active[i];
      if (skill.IsDestroyed || skill.IsStance != isStance) {
        continue;
      }
      if (slot-- == 0) {
        return i;
      }
    }
    return -1;
  }
}
