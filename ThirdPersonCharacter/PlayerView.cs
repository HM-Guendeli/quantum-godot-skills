namespace Starter.ThirdPersonCharacter {
  using Godot;
  using Quantum;

  /// <summary>
  /// The view of a player character (the Unity sample's <c>PlayerView</c>): the base class moves the character to its
  /// entity's predicted pose; for the player of this machine the camera follows the <see cref="CameraHandle"/> after the
  /// <see cref="CameraPivot"/> turned to the input's look rotation. The handle is turned half a turn about y, because a
  /// Godot camera looks along its -z and a Unity camera along its +z. The animator parameters and the footstep sounds of
  /// the Unity view wait for the sample's art (sample README). Main thread.
  /// </summary>
  public partial class PlayerView : QuantumEntityView {
    /// <summary>The player's input, which holds the look rotation.</summary>
    [Export] public PlayerInput Input;

    /// <summary>Turned to the look rotation; the camera handle is its child.</summary>
    [Export] public Node3D CameraPivot;

    /// <summary>Where the camera of the local player is placed.</summary>
    [Export] public Node3D CameraHandle;

    bool _isLocal;

    protected override void OnActivate(Frame frame) {
      _isLocal = Game.PlayerIsLocal(frame.Get<PlayerLink>(EntityRef).PlayerRef);
    }

    protected override void OnUpdateView() {
      // Only the camera of the local player; Unity does this in OnLateUpdateView, here OnUpdateView runs after the
      // character moved.
      if (!_isLocal) {
        return;
      }
      var look = Input.LookRotation;
      CameraPivot.GlobalBasis = Basis.FromEuler(new Vector3(Mathf.DegToRad(look.X), Mathf.DegToRad(look.Y), 0), EulerOrder.Yxz);
      if (GetViewport().GetCamera3D() is { } camera) {
        camera.GlobalTransform = CameraHandle.GlobalTransform;
      }
    }
  }
}
