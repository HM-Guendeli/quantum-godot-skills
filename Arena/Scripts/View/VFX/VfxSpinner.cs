namespace SkillsArena;

using Godot;

/// <summary>Turns its parent and moves it up and down.</summary>
[GlobalClass]
public partial class VfxSpinner : VfxBehaviour {
  [Export] public Vector3 Axis = Vector3.Up;
  [Export] public float DegreesPerSecond = 90;
  [Export] public float BobAmplitude;
  [Export] public float BobFrequency = 1;
  [Export] public float BobPhase;

  Godot.Transform3D _base;
  float _time;

  public override void _Ready() {
    base._Ready();
    _base = Target.Transform;
  }

  public override void _ExitTree() {
    Target.Transform = _base;   // for the next use of the effect
  }

  protected override void OnShow() {
    _time = 0;
  }

  protected override void OnUpdate(float deltaTime) {
    _time += deltaTime;
    Target.Quaternion = _base.Basis.GetRotationQuaternion() * new Quaternion(Axis.Normalized(), Mathf.DegToRad(DegreesPerSecond * _time));
    if (BobAmplitude != 0) {
      Target.Position = _base.Origin + Vector3.Up * (Mathf.Sin((_time * BobFrequency + BobPhase) * Mathf.Tau) * BobAmplitude);
    }
  }
}
