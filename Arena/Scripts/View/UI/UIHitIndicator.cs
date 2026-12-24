namespace SkillsArena;

using Godot;

/// <summary>Colors the border of the window red when the player takes damage. Main thread.</summary>
public partial class UIHitIndicator : TextureRect {
  [Export] public float MinAlpha = 0.15f;
  [Export] public float MaxAlpha = 0.6f;

  /// <summary>The part of the health that shows <see cref="MaxAlpha"/>.</summary>
  [Export] public float FullRatio = 0.1f;
  [Export] public float FadeDuration = 0.5f;

  float _alpha;

  /// <param name="damageRatio">The damage as a part of the health.</param>
  public void Show(float damageRatio) {
    _alpha = Mathf.Max(_alpha, Mathf.Lerp(MinAlpha, MaxAlpha, Mathf.Clamp(damageRatio / FullRatio, 0, 1)));
    Refresh();
  }

  public override void _Ready() => Refresh();

  public override void _Process(double delta) {
    if (_alpha > 0) {
      _alpha = Mathf.MoveToward(_alpha, 0, (float)delta * MaxAlpha / FadeDuration);
      Refresh();
    }
  }

  void Refresh() {
    SelfModulate = SelfModulate with { A = _alpha };
    Visible = _alpha > 0;
  }
}
