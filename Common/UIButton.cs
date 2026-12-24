namespace Starter {
  using Godot;

  /// <summary>
  /// A button with the colour tint transition of the Unity sample's buttons: its <see cref="Target"/> graphic is tinted
  /// with <see cref="NormalColor"/>, <see cref="HighlightedColor"/> (hovered), <see cref="PressedColor"/> or
  /// <see cref="DisabledColor"/>, multiplied with the target's own <c>SelfModulate</c>, and fades to a new tint in
  /// <see cref="FadeDuration"/> seconds, as Unity's <c>ColorBlock</c> does. The button draws no box itself (the UI
  /// theme's empty styles): the target is one of its children, drawn behind it (<c>show_behind_parent</c>) when the
  /// button's own text goes on top. Main thread.
  /// </summary>
  public partial class UIButton : Button {
    /// <summary>The graphic the tint applies to.</summary>
    [Export] public CanvasItem Target;

    /// <summary>The tint while the button is neither hovered, pressed nor disabled.</summary>
    [Export] public Color NormalColor = Colors.White;

    /// <summary>The tint while the mouse is over the button.</summary>
    [Export] public Color HighlightedColor = new(0.9607843f, 0.9607843f, 0.9607843f);

    /// <summary>The tint while the button is held down.</summary>
    [Export] public Color PressedColor = new(0.78431374f, 0.78431374f, 0.78431374f);

    /// <summary>The tint while the button is disabled.</summary>
    [Export] public Color DisabledColor = new(0.78431374f, 0.78431374f, 0.78431374f, 0.5019608f);

    /// <summary>Seconds a change of tint takes.</summary>
    [Export] public float FadeDuration = 0.1f;

    Color _base;
    Color _tint;
    Color _from;
    Color _to;
    float _elapsed;

    public override void _Ready() {
      _base = Target.SelfModulate;
      _tint = _from = _to = TintOf(GetDrawMode());
      Target.SelfModulate = _base * _tint;
    }

    public override void _Process(double delta) {
      var tint = TintOf(GetDrawMode());
      if (tint != _to) {
        _from = _tint;
        _to = tint;
        _elapsed = 0;
      }
      if (_tint == _to) {
        return;
      }
      _elapsed += (float)delta;
      _tint = _elapsed >= FadeDuration ? _to : _from.Lerp(_to, _elapsed / FadeDuration);
      Target.SelfModulate = _base * _tint;
    }

    Color TintOf(DrawMode mode) {
      return mode switch {
        DrawMode.Hover => HighlightedColor,
        DrawMode.Pressed or DrawMode.HoverPressed => PressedColor,
        DrawMode.Disabled => DisabledColor,
        _ => NormalColor,
      };
    }
  }
}
