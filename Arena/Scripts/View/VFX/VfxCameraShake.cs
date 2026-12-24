namespace SkillsArena;

using Godot;

/// <summary>Shakes the player's camera, less the further away it is.</summary>
[GlobalClass]
public partial class VfxCameraShake : VfxBehaviour {
  [Export] public float Delay;
  [Export] public float Strength = 0.5f;
  [Export] public float Duration = 0.5f;
  [Export] public float Radius = 40;

  float _time;
  bool _isShaken;

  protected override void OnShow() {
    _time = 0;
    _isShaken = false;
  }

  protected override void OnUpdate(float deltaTime) {
    _time += deltaTime;
    if (_isShaken || _time < Delay) {
      return;
    }
    _isShaken = true;
    if (ViewContext.Find(this)?.PlayerCamera is { } camera) {
      var falloff = 1 - camera.GlobalPosition.DistanceTo(Target.GlobalPosition) / Radius;
      if (falloff > 0) {
        camera.Shake(Strength * falloff, Duration);
      }
    }
  }
}
