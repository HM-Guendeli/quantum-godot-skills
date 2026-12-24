namespace Starter.Platformer {
  using Godot;
  using Quantum;

  /// <summary>
  /// The view of a coin (the Unity sample's <c>CoinView</c>): the coin spins and sparkles while it can be collected, is hidden while
  /// it waits to come back (<see cref="Coin.IsActive"/>), and plays a sound when a player collects it. Main thread.
  /// </summary>
  public partial class CoinView : QuantumEntityView {
    /// <summary>The coin's model, which spins and hides.</summary>
    [Export] public Node3D VisualRoot;

    /// <summary>The sparkles around the coin, emitted while it can be collected.</summary>
    [Export] public CpuParticles3D Particles;

    /// <summary>Played when the coin is collected.</summary>
    [Export] public AudioStreamPlayer3D CollectedSound;

    /// <summary>Degrees per second the coin spins.</summary>
    [Export] public float RotationSpeed = 90f;

    protected override void OnActivate(Frame frame) {
      SubscribeEvent<EventCoinCollected>(OnCoinCollected);
      // Each coin starts at its own angle.
      VisualRoot.RotateY(Mathf.DegToRad((float)GD.RandRange(0.0, 360.0)));
    }

    protected override void OnUpdateView() {
      var frame = PredictedFrame;
      var isActive = frame.Get<Coin>(EntityRef).IsActive(frame);
      VisualRoot.Visible = isActive;
      Particles.Emitting = isActive;
      if (isActive) {
        VisualRoot.RotateY(Mathf.DegToRad(RotationSpeed * (float)GetProcessDeltaTime()));
      }
    }

    void OnCoinCollected(EventCoinCollected e) {
      if (e.Entity != EntityRef) {
        return;
      }
      CollectedSound.Play();
    }
  }
}
