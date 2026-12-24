namespace SkillsArena;

using System.Collections.Generic;
using Godot;

/// <summary>
/// The stick, the jump button and the area to look around on a touch screen, for several fingers at once. The skills are
/// used by touching their slots. Main thread.
/// </summary>
public partial class UITouchControls : Control {
  /// <summary>How far the knob moves.</summary>
  [Export] public float Range = 70;
  [Export] public Control LookArea;
  [Export] public Control MoveStick;
  [Export] public Control Knob;
  [Export] public Control JumpButton;

  readonly Dictionary<int, Control> _fingers = new();
  PlayerInput _input;
  Vector2 _knobPlace;

  public override void _Ready() {
    _knobPlace = Knob.Position;
    VisibilityChanged += Reset;
  }

  /// <summary>Sends the touches to <paramref name="input"/>.</summary>
  public void Bind(PlayerInput input) {
    _input = input;
  }

  public override void _Input(InputEvent @event) {
    if (_input == null || !IsVisibleInTree()) {
      return;
    }
    if (@event is InputEventScreenTouch touch) {
      if (touch.Pressed) {
        var control = Contains(Knob, touch.Position) ? Knob : Contains(JumpButton, touch.Position) ? JumpButton
          : GetViewport().GuiGetHoveredControl() is not UISkillSlot && Contains(LookArea, touch.Position) ? LookArea : null;
        if (control != null) {
          _fingers[touch.Index] = control;
        }
      } else {
        _fingers.Remove(touch.Index);
      }
      if (!_fingers.ContainsValue(Knob)) {
        Move(Vector2.Zero);
      }
      _input.TouchJump = _fingers.ContainsValue(JumpButton);
    } else if (@event is InputEventScreenDrag drag && _fingers.TryGetValue(drag.Index, out var control)) {
      if (control == Knob) {
        var center = MoveStick.GetGlobalTransform() * (MoveStick.Size / 2);
        Move(((drag.Position - center) / MoveStick.GetGlobalTransform().Scale).LimitLength(Range) / Range);
      } else if (control == LookArea) {
        _input.AddLookDelta(drag.Relative);
      }
    }
  }

  void Move(Vector2 direction) {
    Knob.Position = _knobPlace + direction * Range;
    _input.TouchMove = new Vector2(direction.X, -direction.Y);
  }

  void Reset() {
    _fingers.Clear();
    if (_input != null) {
      Move(Vector2.Zero);
      _input.TouchJump = false;
    }
  }

  static bool Contains(Control control, Vector2 point) => control.GetGlobalRect().HasPoint(point);
}
