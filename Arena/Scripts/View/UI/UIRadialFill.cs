namespace SkillsArena;

using System.Collections.Generic;
using Godot;

/// <summary>A dark overlay that covers a part of a rectangle, counterclockwise from the top. Main thread.</summary>
[Tool]
public partial class UIRadialFill : Control {
  float _amount;

  /// <summary>0 to 1.</summary>
  [Export(PropertyHint.Range, "0,1")]
  public float Amount {
    get => _amount;
    set {
      value = Mathf.Clamp(value, 0, 1);
      if (value != _amount) {
        _amount = value;
        QueueRedraw();
      }
    }
  }

  public override void _Draw() {
    if (_amount <= 0) {
      return;
    }
    if (_amount >= 1) {
      DrawRect(new Rect2(Vector2.Zero, Size), Colors.White);
      return;
    }
    // Eighths of the turn end in the corners and the middles of the sides.
    var points = new List<Vector2> { Size / 2 };
    for (var i = 0; i / 8f < _amount; ++i) {
      points.Add(Edge(i / 8f));
    }
    points.Add(Edge(_amount));
    DrawColoredPolygon(points.ToArray(), Colors.White);
  }

  /// <summary>The point on the border of the rectangle after a part of the turn.</summary>
  Vector2 Edge(float turn) {
    var direction = Vector2.Up.Rotated(-turn * Mathf.Tau);
    return Size / 2 * (Vector2.One + direction / Mathf.Max(Mathf.Abs(direction.X), Mathf.Abs(direction.Y)));
  }
}
