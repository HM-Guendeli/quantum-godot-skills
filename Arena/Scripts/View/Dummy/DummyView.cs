namespace SkillsArena;

using Godot;
using Quantum;

/// <summary>The view of a training dummy: shows crossed-out eyes while it is dead. Main thread.</summary>
public partial class DummyView : QuantumEntityView {
  [Export] public Node3D DeadEyes;
  [Export] public float PopDuration = 0.18f;

  Vector3 _scale;
  float _deadTime;

  public override void _Ready() {
    base._Ready();
    _scale = DeadEyes.Scale;
    DeadEyes.Visible = false;
  }

  protected override void OnActivate(Frame frame) {
    DeadEyes.Visible = false;
  }

  protected override void OnUpdateView() {
    var isDead = PredictedFrame.TryGet(EntityRef, out Attributes attributes) && !attributes.IsAlive;
    if (isDead != DeadEyes.Visible) {
      DeadEyes.Visible = isDead;
      _deadTime = 0;
    }
    if (isDead) {
      _deadTime += (float)GetProcessDeltaTime();
      var remaining = 1 - Mathf.Clamp(_deadTime / PopDuration, 0, 1);
      DeadEyes.Scale = _scale * Mathf.Lerp(1.6f, 1.0f, 1 - remaining * remaining);
    }
  }
}
