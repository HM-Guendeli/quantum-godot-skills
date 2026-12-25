namespace SkillsArena;

using Godot;
using Photon.Deterministic;
using Quantum;

/// <summary>
/// Puts its parent on the ground below. The ground is what the simulation has there, its static colliders: the level
/// has no Godot physics.
/// </summary>
[GlobalClass]
public partial class VfxGround : VfxBehaviour {
  [Export] public float Height = 0.02f;
  [Export] public float SearchAbove = 0.5f;
  [Export] public float MaxDistance = 6;
  /// <summary>Searches the ground in every frame instead of once.</summary>
  [Export] public bool Follow;

  float? _ground;
  Vector3 _home;

  public override void _Ready() {
    base._Ready();
    ProcessPriority = 600;
    _home = Target.Position;
  }

  public override void _ExitTree() {
    // The next search, for another use of the effect, starts from its own place.
    Target.Position = _home;
  }

  protected override void OnShow() {
    Resample();
  }

  protected override void OnUpdate(float deltaTime) {
    // The effects of the level's own entities show up before the simulation can answer.
    if (Follow || _ground == null) {
      Resample();
    } else {
      Apply();
    }
  }

  /// <summary>Searches the ground again, after the effect was moved.</summary>
  public void Resample() {
    _ground = Sample();
    Apply();
  }

  void Apply() {
    if (_ground is { } ground) {
      var position = Target.GlobalPosition;
      position.Y = ground + Height;
      Target.GlobalPosition = position;
    }
  }

  float? Sample() {
    var frame = QuantumRunner.Default?.Game?.Frames?.Predicted;
    if (frame == null || frame.Map == null) {
      return null;
    }
    var hit = frame.Physics3D.Raycast(GodotSpace.ToQuantum(Target.GlobalPosition + Vector3.Up * SearchAbove), FPVector3.Down,
      FP.FromFloat_UNSAFE(MaxDistance), -1, QueryOptions.HitStatics | QueryOptions.ComputeDetailedInfo);
    return hit.HasValue ? GodotSpace.ToGodot(hit.Value.Point).Y : null;
  }
}
