namespace SkillsArena;

using Godot;

/// <summary>The list of the keys or gamepad buttons, which the player can close. Main thread.</summary>
public partial class UIControls : Control {
  [Export] public Control Keyboard;
  [Export] public Control Gamepad;
  [Export] public BaseButton KeyboardClose;
  [Export] public BaseButton GamepadClose;

  /// <summary>Opens the list again.</summary>
  [Export] public BaseButton Info;

  bool _isClosed;

  public override void _Ready() {
    KeyboardClose.Pressed += () => _isClosed = true;
    GamepadClose.Pressed += () => _isClosed = true;
    Info.Pressed += () => _isClosed = false;
  }

  public void Refresh(PlayerInput input) {
    Keyboard.Visible = !input.IsTouch && !_isClosed && !input.IsGamepad;
    Gamepad.Visible = !input.IsTouch && !_isClosed && input.IsGamepad;
    Info.Visible = !input.IsTouch && _isClosed;
  }
}
