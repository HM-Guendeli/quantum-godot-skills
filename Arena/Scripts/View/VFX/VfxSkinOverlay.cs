namespace SkillsArena;

using System.Linq;
using Godot;

/// <summary>Draws a material over the skinned meshes of the character that the effect is attached to, as long as it lives.</summary>
[GlobalClass]
public partial class VfxSkinOverlay : VfxBehaviour {
  static readonly StringName Strength = "strength";

  [Export] public ShaderMaterial Material;
  [Export] public float FadeIn = 0.25f;
  [Export] public float FadeOut = 0.5f;
  /// <summary>Covers the parent of the effect. Otherwise the effect itself.</summary>
  [Export] public bool AttachToParent = true;

  VfxOverlay _overlay;
  float _strength;
  float _time;
  float _fadeOutTime;
  float _fadeOutDuration = -1;

  public override void _Ready() {
    base._Ready();
    OnDespawn(Target, delay => {
      if (delay > 0) {
        _fadeOutTime = 0;
        _fadeOutDuration = Mathf.Min(FadeOut, delay);
      }
    });
  }

  public override void _ExitTree() {
    _overlay?.Detach();
    _overlay = null;
  }

  protected override void OnShow() {
    _time = 0;
    _fadeOutDuration = -1;
  }

  protected override void OnUpdate(float deltaTime) {
    if (_overlay == null) {
      var host = AttachToParent ? Target.GetParent() : Target;
      _strength = Material.GetShaderParameter(Strength).AsSingle();
      _overlay = new VfxOverlay(Material, Find<MeshInstance3D>(host).Where(m => m.Skin != null));
    }
    _time += deltaTime;
    var strength = FadeIn > 0 ? Mathf.Min(1, _time / FadeIn) : 1;
    if (_fadeOutDuration >= 0) {
      _fadeOutTime += deltaTime;
      strength = Mathf.Min(strength, _fadeOutDuration > 0 ? 1 - _fadeOutTime / _fadeOutDuration : 0);
    }
    _overlay.SetStrength(Mathf.Clamp(strength, 0, 1) * _strength);
  }
}
