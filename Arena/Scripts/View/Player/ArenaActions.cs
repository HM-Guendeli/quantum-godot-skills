namespace SkillsArena;

using Godot;

/// <summary>
/// The Arena's input actions and their default bindings (Unity's <c>ArenaInput.inputactions</c>). They are added to the
/// <see cref="InputMap"/> when the level starts, because the project has no input map. An action that the project defines
/// itself (Project Settings, Input Map) keeps the project's bindings.
/// </summary>
public static class ArenaActions {
  public const int SkillCount = 10;
  public const int StanceCount = 2;

  public static readonly StringName MoveLeft = "arena_move_left";
  public static readonly StringName MoveRight = "arena_move_right";
  public static readonly StringName MoveForward = "arena_move_forward";
  public static readonly StringName MoveBack = "arena_move_back";
  public static readonly StringName LookLeft = "arena_look_left";
  public static readonly StringName LookRight = "arena_look_right";
  public static readonly StringName LookUp = "arena_look_up";
  public static readonly StringName LookDown = "arena_look_down";
  public static readonly StringName ZoomIn = "arena_zoom_in";
  public static readonly StringName ZoomOut = "arena_zoom_out";
  public static readonly StringName Jump = "arena_jump";
  public static readonly StringName Strafe = "arena_strafe";

  /// <summary>One action per slot of the skill bar.</summary>
  public static readonly StringName[] Skills = Names("arena_skill_", SkillCount);

  /// <summary>One action per stance.</summary>
  public static readonly StringName[] Stances = Names("arena_stance_", StanceCount);

  const float Deadzone = 0.1f;

  /// <summary>Adds the actions that the input map does not have yet.</summary>
  public static void Register() {
    Add(MoveLeft, PhysicalKey(Key.A), Axis(JoyAxis.LeftX, -1));
    Add(MoveRight, PhysicalKey(Key.D), Axis(JoyAxis.LeftX, 1));
    Add(MoveForward, PhysicalKey(Key.W), Axis(JoyAxis.LeftY, -1));
    Add(MoveBack, PhysicalKey(Key.S), Axis(JoyAxis.LeftY, 1));
    Add(LookLeft, Axis(JoyAxis.RightX, -1));
    Add(LookRight, Axis(JoyAxis.RightX, 1));
    Add(LookUp, Axis(JoyAxis.RightY, -1));
    Add(LookDown, Axis(JoyAxis.RightY, 1));
    Add(ZoomIn, Button(JoyButton.DpadUp));
    Add(ZoomOut, Button(JoyButton.DpadDown));
    Add(Jump, PhysicalKey(Key.Space), Button(JoyButton.A));
    Add(Strafe, Mouse(MouseButton.Right), Axis(JoyAxis.TriggerLeft, 1));

    Add(Skills[0], PhysicalKey(Key.Key1), PhysicalKey(Key.Kp1), Mouse(MouseButton.Left), Axis(JoyAxis.TriggerRight, 1));
    Add(Skills[1], PhysicalKey(Key.Key2), PhysicalKey(Key.Kp2), Button(JoyButton.X));
    Add(Skills[2], PhysicalKey(Key.Key3), PhysicalKey(Key.Kp3), Button(JoyButton.Y));
    Add(Skills[3], PhysicalKey(Key.Key4), PhysicalKey(Key.Kp4), Button(JoyButton.B));
    Add(Skills[4], PhysicalKey(Key.Key5), PhysicalKey(Key.Kp5), Button(JoyButton.LeftShoulder));
    Add(Skills[5], PhysicalKey(Key.Key6), PhysicalKey(Key.Kp6), Button(JoyButton.RightShoulder));
    Add(Skills[6], PhysicalKey(Key.Key7), PhysicalKey(Key.Kp7));
    Add(Skills[7], PhysicalKey(Key.Key8), PhysicalKey(Key.Kp8));
    Add(Skills[8], PhysicalKey(Key.Key9), PhysicalKey(Key.Kp9));
    Add(Skills[9], PhysicalKey(Key.Key0), PhysicalKey(Key.Kp0));

    Add(Stances[0], PhysicalKey(Key.Q), Button(JoyButton.DpadLeft));
    Add(Stances[1], PhysicalKey(Key.E), Button(JoyButton.DpadRight));
  }

  static void Add(StringName action, params InputEvent[] events) {
    if (InputMap.HasAction(action)) {
      return;
    }
    // A trigger counts as pressed at half its way, a stick moves from the dead zone on.
    var isStick = action.ToString().StartsWith("arena_move", System.StringComparison.Ordinal)
      || action.ToString().StartsWith("arena_look", System.StringComparison.Ordinal);
    InputMap.AddAction(action, isStick ? Deadzone : 0.5f);
    foreach (var @event in events) {
      InputMap.ActionAddEvent(action, @event);
    }
  }

  static InputEventKey PhysicalKey(Key key) => new() { PhysicalKeycode = key, Device = -1 };
  static InputEventMouseButton Mouse(MouseButton button) => new() { ButtonIndex = button, Device = -1 };
  static InputEventJoypadButton Button(JoyButton button) => new() { ButtonIndex = button, Device = -1 };
  static InputEventJoypadMotion Axis(JoyAxis axis, float direction) => new() { Axis = axis, AxisValue = direction, Device = -1 };

  static StringName[] Names(string prefix, int count) {
    var names = new StringName[count];
    for (var i = 0; i < count; ++i) {
      names[i] = prefix + (i + 1);
    }
    return names;
  }
}
