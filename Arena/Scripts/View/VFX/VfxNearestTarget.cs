namespace SkillsArena;

using Godot;
using Quantum;

/// <summary>
/// Points an effect of a character at the nearest other entity with a <see cref="VfxAimTarget"/>, or ahead when there is
/// none in the radius: it moves the anchors there and stretches the tethers from the character to it. Only the picture:
/// the simulation decides on its own what the skill hits.
/// </summary>
[GlobalClass]
public partial class VfxNearestTarget : VfxBehaviour {
  [Export] public float Radius = 4;
  [Export] public float FallbackDistance = 2.5f;
  [Export] public float FallbackHeight = 1.1f;
  [Export] public Node3D[] Anchors = System.Array.Empty<Node3D>();
  [Export] public VfxTether[] Tethers = System.Array.Empty<VfxTether>();

  VfxAimTarget _nearest;
  VfxAimTarget _origin;
  Vector3 _position;

  public override void _Ready() {
    base._Ready();
    ProcessPriority = 650;
  }

  protected override void OnShow() {
    var origin = Target.GlobalPosition;
    var own = EntityNodeOf(Target);
    _position = origin + Target.GlobalBasis.Z.Normalized() * FallbackDistance + Vector3.Up * FallbackHeight;
    _nearest = null;
    _origin = null;
    var best = Radius * Radius;
    foreach (var node in GetTree().GetNodesInGroup(VfxAimTarget.Group)) {
      var target = (VfxAimTarget)node;
      if (own != null && own.IsAncestorOf(target)) {
        _origin = target;
        continue;
      }
      var delta = target.GlobalPosition - origin;
      delta.Y = 0;
      if (delta.LengthSquared() < best) {
        best = delta.LengthSquared();
        _nearest = target;
      }
    }
    Apply();
  }

  protected override void OnUpdate(float deltaTime) {
    if (_nearest != null) {
      Apply();
    }
  }

  void Apply() {
    if (_nearest != null) {
      if (IsInstanceValid(_nearest) && _nearest.IsInsideTree()) {
        _position = _nearest.GlobalPosition;
      } else {
        _nearest = null;   // the target is gone, its last place remains
      }
    }
    var origin = IsInstanceValid(_origin) ? _origin.GlobalPosition : Target.GlobalPosition + Vector3.Up * FallbackHeight;
    var delta = _position - origin;
    var aim = delta.LengthSquared() > 0.0001f ? LookRotation(delta) : Target.GlobalBasis.Orthonormalized();
    foreach (var anchor in Anchors) {
      anchor.GlobalTransform = new Godot.Transform3D(aim.ScaledLocal(anchor.Scale), _position);
    }
    foreach (var tether in Tethers) {
      tether.SetTarget(_position);
    }
  }

  // The node of the entity that the effect is attached to: the closest ancestor with a view.
  static Node EntityNodeOf(Node node) {
    for (var parent = node.GetParent(); parent != null; parent = parent.GetParent()) {
      for (int i = 0, count = parent.GetChildCount(); i < count; ++i) {
        if (parent.GetChild(i) is QuantumEntityView) {
          return parent;
        }
      }
    }
    return null;
  }
}
