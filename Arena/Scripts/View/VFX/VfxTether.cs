namespace SkillsArena;

using Godot;

/// <summary>Stretches a beam, and what belongs to it, from its parent to a target. <see cref="VfxNearestTarget"/> sets the target.</summary>
[GlobalClass]
public partial class VfxTether : VfxBehaviour {
  /// <summary>The mesh, one meter long.</summary>
  [Export] public Node3D Beam;
  [Export] public float Thickness = 1;
  /// <summary>Particles along the beam: their emission shape gets its length.</summary>
  [Export] public VfxGpuParticles Flow;
  [Export] public Node3D EndCap;

  ShaderMaterial _flow;
  Vector3 _shapeScale;
  Vector3 _end;
  bool _hasEnd;

  public override void _Ready() {
    base._Ready();
    ProcessPriority = 700;
    if (Flow != null) {
      // Its own copy: other instances of the scene share the material.
      _flow = (ShaderMaterial)Flow.ProcessMaterial.Duplicate();
      _shapeScale = _flow.GetShaderParameter("shape_scale").AsVector3();
      Flow.ProcessMaterial = _flow;
    }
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
    if (_flow != null) {
      _flow.SetShaderParameter("shape_scale", _shapeScale with { Z = length * 0.9f });
      _flow.SetShaderParameter("shape_position", new Vector3(0, 0, length * 0.55f));
    }
    if (EndCap != null) {
      EndCap.Position = new Vector3(0, 0, length);
    }
  }
}
