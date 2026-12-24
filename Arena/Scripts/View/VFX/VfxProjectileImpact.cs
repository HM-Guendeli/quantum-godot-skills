namespace SkillsArena;

using Godot;
using Quantum;

/// <summary>Spawns an effect where the entity, whose node is its parent, disappears.</summary>
[GlobalClass]
public partial class VfxProjectileImpact : Node, IEntityViewListener {
  [Export] public PackedScene Impact;
  [Export] public Vector3 Offset = new(0, 0.9f, 0);

  public void OnActivate(QuantumEntityView view, Frame frame) { }
  public void OnUpdateView(QuantumEntityView view) { }
  public void OnGameChanged(QuantumEntityView view) { }

  public void OnDeactivate(QuantumEntityView view) {
    var root = GetParent<Node3D>();
    if (Impact != null && view.Manager != null && view.Manager.IsInsideTree()) {
      VfxBehaviour.Spawn(Impact, view.Manager, root.GlobalPosition + Offset, root.GlobalBasis.GetRotationQuaternion());
    }
  }
}
