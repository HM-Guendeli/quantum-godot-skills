namespace SkillsArena;

using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Ends the effect, a child of whose root it is, softly when it is despawned: no more particles, the living ones fade
/// out over the despawn delay, and the meshes and clips are gone at once.
/// </summary>
[GlobalClass]
public partial class VfxStopOnDespawn : VfxBehaviour {
  readonly List<(MeshInstance3D Mesh, uint Layers)> _hidden = new();
  VfxGpuParticles[] _systems;
  float _time;
  float _duration;

  public override void _Ready() {
    base._Ready();
    OnDespawn(Target, OnDeinitialized);
  }

  public override void _ExitTree() {
    // For the next use of the effect.
    foreach (var (mesh, layers) in _hidden.Where(h => IsInstanceValid(h.Mesh))) {
      mesh.Layers = layers;
    }
    _hidden.Clear();
    _systems = null;
  }

  protected override void OnUpdate(float deltaTime) {
    if (_systems == null) {
      return;
    }
    _time += deltaTime;
    foreach (var system in _systems.Where(IsInstanceValid)) {
      system.Fade = Mathf.Clamp(1 - _time / _duration, 0, 1);
    }
  }

  void OnDeinitialized(float delay) {
    if (delay <= 0) {
      return;
    }
    _systems = Find<VfxGpuParticles>(Target).ToArray();
    _time = 0;
    _duration = delay;
    foreach (var system in _systems) {
      system.StopEmitting();
    }
    foreach (var mesh in Find<MeshInstance3D>(Target)) {
      _hidden.Add((mesh, mesh.Layers));
      mesh.Layers = 0;   // not Visible, which would also hide its children
    }
    foreach (var animation in Find<VfxAnimation>(Target)) {
      animation.Pause();
    }
  }
}
