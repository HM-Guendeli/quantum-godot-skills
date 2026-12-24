namespace SkillsArena;

using System.Linq;
using Godot;
using Quantum;

/// <summary>Flashes and bumps the model of an entity that takes damage. A child of the entity's node.</summary>
[GlobalClass]
public partial class VfxHitEffects : Node, IEntityViewListener {
  static readonly StringName Strength = "strength";

  [Export] public Node3D Model;
  [Export] public ShaderMaterial FlashMaterial;
  [Export] public float ScaleBump = 0.04f;
  [Export] public float Duration = 0.25f;

  Vector3 _modelScale;
  VfxOverlay _flash;
  float _time;

  public override void _Ready() {
    _modelScale = Model.Scale;
  }

  /// <summary>Whether the effect is running.</summary>
  public bool IsPlaying { get; private set; }

  public void OnActivate(QuantumEntityView view, Frame frame) {
    view.SubscribeEvent<EventDamage>(damage => {
      if (damage.Entity == view.EntityRef && damage.Applied > 0) {
        Play();
      }
    });
  }

  public void OnUpdateView(QuantumEntityView view) {
    if (!IsPlaying) {
      return;
    }
    _time += (float)GetProcessDeltaTime();
    if (_time >= Duration) {
      Stop();
      return;
    }
    var weight = 1 - _time / Duration;
    weight *= weight;
    Model.Scale = _modelScale * (1 + ScaleBump * weight);
    _flash?.SetStrength(FlashMaterial.GetShaderParameter(Strength).AsSingle() * weight);
  }

  public void OnDeactivate(QuantumEntityView view) => Stop();

  public void OnGameChanged(QuantumEntityView view) { }

  void Play() {
    IsPlaying = true;
    _time = 0;
    if (_flash == null && FlashMaterial != null) {
      _flash = new VfxOverlay(FlashMaterial, VfxBehaviour.Find<MeshInstance3D>(Model));
    }
  }

  void Stop() {
    if (!IsPlaying) {
      return;
    }
    IsPlaying = false;
    Model.Scale = _modelScale;
    _flash?.Detach();
    _flash = null;
  }
}
