namespace SkillsArena;

using Godot;
using Quantum;

/// <summary>Spawns an effect when the entity, whose node is its parent, heals somebody, once per tick.</summary>
[GlobalClass]
public partial class VfxSpawnOnHeal : Node, IEntityViewListener {
  [Export] public PackedScene Scene;

  int _lastTick;

  public void OnActivate(QuantumEntityView view, Frame frame) {
    var root = GetParent<Node3D>();
    view.SubscribeEvent<EventHeal>(heal => {
      if (Scene == null || heal.Source.Entity != view.EntityRef || heal.Amount <= 0 || heal.Tick == _lastTick) {
        return;
      }
      _lastTick = heal.Tick;
      VfxBehaviour.Spawn(Scene, view.Manager, root.GlobalPosition, root.GlobalBasis.GetRotationQuaternion());
    });
  }

  public void OnUpdateView(QuantumEntityView view) { }
  public void OnDeactivate(QuantumEntityView view) { }
  public void OnGameChanged(QuantumEntityView view) { }
}
