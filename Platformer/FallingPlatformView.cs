namespace Starter.Platformer {
  using Godot;
  using Quantum;

  /// <summary>
  /// The view of a platform that falls when a player steps on it (the Unity sample's <c>FallingPlatformView</c>): plays
  /// a sound when it starts to fall. Main thread.
  /// </summary>
  public partial class FallingPlatformView : QuantumEntityView {
    /// <summary>Played when the platform starts to fall.</summary>
    [Export] public AudioStreamPlayer3D FallSound;

    protected override void OnActivate(Frame frame) {
      SubscribeEvent<EventPlatformFell>(OnPlatformFell);
    }

    void OnPlatformFell(EventPlatformFell e) {
      if (e.Entity != EntityRef) {
        return;
      }
      FallSound.Play();
    }
  }
}
