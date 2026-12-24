namespace SkillsArena;

using System.Linq;
using Godot;

/// <summary>
/// Ends the effect, a child of whose root it is, softly when it is despawned: no more particles, the living ones fade
/// out over the despawn delay, and the meshes and clips are gone at once.
/// </summary>
[GlobalClass]
public partial class VfxStopOnDespawn : VfxBehaviour {
  IVfxParticles[] _systems;
  float _time;
  float _duration;

  public override void _Ready() {
    base._Ready();
    OnDespawn(Target, OnDeinitialized);
  }

  protected override void OnUpdate(float deltaTime) {
    if (_systems == null) {
      return;
    }
    _time += deltaTime;
    foreach (var system in _systems.Where(s => IsInstanceValid((Node)s))) {
      system.Fade = Mathf.Clamp(1 - _time / _duration, 0, 1);
    }
  }

  void OnDeinitialized(float delay) {
    if (delay <= 0) {
      return;
    }
    _systems = Find<IVfxParticles>(Target).ToArray();
    _time = 0;
    _duration = delay;
    foreach (var system in _systems) {
      system.StopEmitting();
    }
    foreach (var mesh in Find<MeshInstance3D>(Target)) {
      mesh.Layers = 0;   // not Visible, which would also hide its children
    }
    foreach (var animation in Find<VfxAnimation>(Target)) {
      animation.Pause();
    }
  }
}
