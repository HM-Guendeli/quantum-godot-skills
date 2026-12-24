namespace SkillsArena;

using System;
using Godot;
using Quantum;

/// <summary>A number that rises over an entity. Main thread.</summary>
public partial class UIFloatingText : Control {
  [Export] public Label Text;
  [Export] public float Lifetime = 1.1f;
  [Export] public float Rise = 80;
  [Export] public float Spread = 40;
  [Export] public float CancelLifetime = 0.3f;
  [Export] public float CancelScale = 0.5f;

  Vector2 _place;
  Vector2 _start;
  Vector2 _drift;
  float _time;
  float _cancelTime;
  bool _isCanceled;
  ColorRect _strike;

  /// <summary>The event that the text shows.</summary>
  public EventKey EventKey { get; private set; }
  public bool IsPlaying => Visible;

  public override void _Ready() {
    _place = Position;
    PivotOffset = new Vector2(Size.X / 2, Size.Y);
    _strike = new ColorRect { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    AddChild(_strike);
  }

  /// <param name="offset">From the usual place; y points down.</param>
  public void Play(EventKey eventKey, string text, Color color, Color border, Vector2 offset) {
    EventKey = eventKey;
    Text.Text = text;
    Text.AddThemeColorOverride("font_color", color);
    Text.AddThemeColorOverride("font_outline_color", border);
    _start = _place + offset + new Vector2(Random.Shared.NextSingle() * 2 - 1, 0) * Spread;
    _drift = new Vector2((Random.Shared.NextSingle() * 0.6f - 0.3f) * Spread, -Rise);
    _time = _cancelTime = 0;
    _isCanceled = false;
    _strike.Visible = false;
    Visible = true;
    Refresh(0);
  }

  /// <summary>Strikes the text through: the prediction was wrong.</summary>
  public void Cancel(Color color) {
    if (_isCanceled) {
      return;
    }
    _isCanceled = true;
    Text.AddThemeColorOverride("font_color", color);
    var fontSize = Text.GetThemeFontSize("font_size");
    var width = Text.GetThemeFont("font").GetStringSize(Text.Text, fontSize: fontSize).X;
    _strike.Color = color;
    _strike.Size = new Vector2(width, fontSize * 0.08f);
    _strike.Position = new Vector2((Size.X - width) / 2, Size.Y - fontSize * 0.55f);
    _strike.Visible = true;
  }

  public void Stop() {
    Visible = false;
    EventKey = default;
  }

  public override void _Process(double delta) {
    if (Visible) {
      Refresh((float)delta);
    }
  }

  void Refresh(float deltaTime) {
    _time += deltaTime;
    var progress = Mathf.Clamp(_time / Lifetime, 0, 1);
    var scale = progress < 0.15f ? Mathf.Lerp(1.4f, 1, progress / 0.15f) : 1;
    var alpha = progress < 0.6f ? 1 : 1 - (progress - 0.6f) / 0.4f;
    if (_isCanceled) {
      _cancelTime += deltaTime;
      var canceled = Mathf.Clamp(_cancelTime / Mathf.Max(CancelLifetime, 0.01f), 0, 1);
      scale *= Mathf.Lerp(1, CancelScale, canceled);
      alpha *= 1 - canceled;
    }
    Position = _start + _drift * (1 - (1 - progress) * (1 - progress));
    Scale = new Vector2(scale, scale);
    Modulate = new Color(1, 1, 1, alpha);
    if (progress >= 1 || alpha <= 0) {
      Stop();
    }
  }
}
