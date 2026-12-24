namespace SkillsArena;

using Godot;

/// <summary>Blurs and darkens the world behind the UI. Covers the window. Main thread.</summary>
public partial class UIBlur : ColorRect {
  static readonly StringName WeightName = "weight";

  [Export] public Shader Shader;

  /// <summary>Stops.</summary>
  [Export] public float Exposure;

  /// <summary>-1 is gray, 0 no change.</summary>
  [Export] public float Saturation;

  ShaderMaterial _material;
  float _weight;

  public override void _Ready() {
    _material = new ShaderMaterial { Shader = Shader };
    _material.SetShaderParameter("exposure", Exposure);
    _material.SetShaderParameter("saturation", Saturation);
    Material = _material;
    Visible = false;
  }

  /// <summary>Fades in or out. Call it every frame.</summary>
  /// <param name="duration">Seconds for the whole way.</param>
  public void Step(bool isVisible, float duration, float deltaTime) {
    var target = isVisible ? 1 : 0;
    if (_weight == target) {
      return;
    }
    _weight = duration > 0 ? Mathf.MoveToward(_weight, target, deltaTime / duration) : target;
    _material.SetShaderParameter(WeightName, _weight);
    Visible = _weight > 0;
  }
}
