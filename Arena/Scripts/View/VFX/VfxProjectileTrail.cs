namespace SkillsArena;

using System.Linq;
using Godot;
using Quantum;

/// <summary>Leaves the particles of a projectile, whose node is its parent, in the world when the projectile disappears.</summary>
[GlobalClass]
public partial class VfxProjectileTrail : Node, IEntityViewListener {
  [Export] public float DrainTime = 1.5f;

  public void OnActivate(QuantumEntityView view, Frame frame) { }
  public void OnUpdateView(QuantumEntityView view) { }
  public void OnGameChanged(QuantumEntityView view) { }

  public void OnDeactivate(QuantumEntityView view) {
    if (view.Manager == null || !view.Manager.IsInsideTree()) {
      return;
    }
    foreach (var system in VfxBehaviour.Find<IVfxParticles>(GetParent()).Where(s => ((Node3D)s).IsVisibleInTree()).ToList()) {
      system.Release(view.Manager, DrainTime);
    }
  }
}
