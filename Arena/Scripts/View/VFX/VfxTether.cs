namespace SkillsArena;

using Godot;

/// <summary>Stretches a beam, and what belongs to it, from its parent to a target. <see cref="VfxNearestTarget"/> sets the target.</summary>
[GlobalClass]
public partial class VfxTether : VfxBehaviour {
  /// <summary>The mesh, one meter long.</summary>
  [Export] public Node3D Beam;
  [Export] public float Thickness = 1;
  [Export] public VfxParticles Flow;
  [Export] public Node3D EndCap;

  Vector3 _end;
  bool _hasEnd;

  public override void _Ready() {
    base._Ready();
    ProcessPriority = 700;
  }

  public void SetTarget(Vector3 end) {
    _end = end;
    _hasEnd = true;
    if (Target != null && Target.IsInsideTree()) {
      Refresh();
    }
  }

  protected override void OnUpdate(float deltaTime) {
    Refresh();
  }

  void Refresh() {
    if (!_hasEnd) {
      return;
    }
    var delta = _end - Target.GlobalPosition;
    var length = delta.Length();
    if (length < 0.001f) {
      return;
    }
    Target.GlobalBasis = LookRotation(delta);
    if (Beam != null) {
      Beam.Scale = new Vector3(Thickness, Thickness, length);
    }
    if (Flow != null) {
      Flow.ShapeScale = Flow.ShapeScale with { Z = length * 0.9f };
      Flow.ShapePosition = new Vector3(0, 0, length * 0.55f);
    }
    if (EndCap != null) {
      EndCap.Position = new Vector3(0, 0, length);
    }
  }
}
