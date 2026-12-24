namespace SkillsArena;

using Godot;

/// <summary>
/// A picture whose borders keep their size when it is stretched: Unity's sliced image. Unlike Godot's
/// <see cref="NinePatchRect"/> it can draw the borders smaller than they are in the texture. Main thread.
/// </summary>
[Tool]
public partial class UISliced : Control {
  Texture2D _texture;
  Vector4 _border;
  float _borderScale = 1;

  [Export]
  public Texture2D Texture {
    get => _texture;
    set => Set(ref _texture, value);
  }

  /// <summary>Pixels of the texture: left, top, right, bottom.</summary>
  [Export]
  public Vector4 Border {
    get => _border;
    set => Set(ref _border, value);
  }

  /// <summary>The size of a pixel of the borders.</summary>
  [Export]
  public float BorderScale {
    get => _borderScale;
    set => Set(ref _borderScale, value);
  }

  void Set<T>(ref T field, T value) {
    if (!Equals(field, value)) {
      field = value;
      QueueRedraw();
    }
  }

  public override void _Draw() {
    if (_texture == null) {
      return;
    }
    var texture = _texture.GetSize();
    var (left, right) = Fit(_border.X * _borderScale, _border.Z * _borderScale, Size.X);
    var (top, bottom) = Fit(_border.Y * _borderScale, _border.W * _borderScale, Size.Y);
    var toX = new[] { 0, left, Size.X - right, Size.X };
    var toY = new[] { 0, top, Size.Y - bottom, Size.Y };
    var fromX = new[] { 0, _border.X, texture.X - _border.Z, texture.X };
    var fromY = new[] { 0, _border.Y, texture.Y - _border.W, texture.Y };
    for (var y = 0; y < 3; ++y) {
      for (var x = 0; x < 3; ++x) {
        var to = new Rect2(toX[x], toY[y], toX[x + 1] - toX[x], toY[y + 1] - toY[y]);
        if (to.Size.X > 0 && to.Size.Y > 0) {
          DrawTextureRectRegion(_texture, to, new Rect2(fromX[x], fromY[y], fromX[x + 1] - fromX[x], fromY[y + 1] - fromY[y]));
        }
      }
    }
  }

  /// <summary>Borders that do not fit shrink.</summary>
  static (float, float) Fit(float a, float b, float size) {
    var scale = a + b > size ? size / (a + b) : 1;
    return (a * scale, b * scale);
  }
}
