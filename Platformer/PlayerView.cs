namespace Starter.Platformer {
  using Godot;
  using Quantum;

  /// <summary>
  /// The view of a Platformer character (the Unity sample's Platformer <c>PlayerView</c>): the base class
  /// moves the character to its entity's predicted pose; this view drives the <see cref="Animator"/> from the KCC's
  /// speed and ground state, plays the footsteps, jump and land sounds, emits the dust, squashes and stretches the
  /// <see cref="ScalingRoot"/> on a jump and a landing, shows the nickname of another player's character, and places the
  /// camera behind the local player's character (as the Third Person Character's view does). Main thread.
  /// </summary>
  public partial class PlayerView : QuantumEntityView {
    /// <summary>The animation tree's parameters for the Unity animator controller's <c>Speed</c> and <c>Grounded</c>.</summary>
    static readonly StringName SpeedParameter = "parameters/Locomotion/blend_position";
    static readonly StringName GroundedCondition = "parameters/conditions/grounded";
    static readonly StringName AirborneCondition = "parameters/conditions/airborne";

    /// <summary>The player's input, which holds the look rotation.</summary>
    [Export] public PlayerInput Input;

    /// <summary>The character's animation tree: Locomotion (idle and walk blended by speed) and Jump.</summary>
    [Export] public AnimationTree Animator;

    /// <summary>Turned to the look rotation; the camera handle is its child.</summary>
    [Export] public Node3D CameraPivot;

    /// <summary>Where the camera of the local player is placed.</summary>
    [Export] public Node3D CameraHandle;

    /// <summary>The root that squashes and stretches.</summary>
    [Export] public Node3D ScalingRoot;

    /// <summary>The nickname above another player's character.</summary>
    [Export] public Label3D Nameplate;

    /// <summary>The looping footsteps, playing while the character walks on the ground.</summary>
    [Export] public AudioStreamPlayer3D FootstepSound;

    /// <summary>Played when the character jumps.</summary>
    [Export] public AudioStreamPlayer3D JumpSound;

    /// <summary>Played when the character lands.</summary>
    [Export] public AudioStreamPlayer3D LandSound;

    /// <summary>The dust behind the feet, emitted while the character walks on the ground.</summary>
    [Export] public CpuParticles3D DustParticles;

    /// <summary>The sample's dust model, whose mesh each dust particle shows.</summary>
    [Export] public PackedScene DustModel;

    bool _isLocal;

    public override void _Ready() {
      base._Ready();
      // A particle shows a mesh, and the dust model is a scene: take its one mesh.
      var model = DustModel.Instantiate<Node3D>();
      DustParticles.Mesh = model.GetChild<MeshInstance3D>(0).Mesh;
      model.Free();
    }

    protected override void OnActivate(Frame frame) {
      SubscribeEvent<EventJumped>(OnJumped);
      SubscribeEvent<EventLanded>(OnLanded);

      var playerRef = frame.Get<PlayerLink>(EntityRef).PlayerRef;
      _isLocal = Game.PlayerIsLocal(playerRef);
      // The nameplate is shown only for other players, not for the local player, cut as every nickname shown.
      Nameplate.Visible = !_isLocal;
      Nameplate.Text = _isLocal ? string.Empty : RuntimePlayer.CutNickname(frame.GetPlayerData(playerRef)?.PlayerNickname);
    }

    protected override void OnUpdateView() {
      var kcc = PredictedFrame.Get<KCC>(EntityRef);
      var speed = kcc.RealSpeed.AsFloat;

      Animator.Set(SpeedParameter, speed);
      Animator.Set(GroundedCondition, kcc.IsGrounded);
      Animator.Set(AirborneCondition, !kcc.IsGrounded);

      // Footsteps and dust while walking on the ground; faster steps while sprinting.
      var walking = kcc.IsGrounded && speed > 1;
      if (walking != FootstepSound.Playing) {
        FootstepSound.Playing = walking;
      }
      FootstepSound.PitchScale = speed > 6 ? 1.5f : 1f;
      DustParticles.Emitting = walking;

      // Back to the normal scale after the jump's stretch or the landing's squash.
      ScalingRoot.Scale = ScalingRoot.Scale.Lerp(Vector3.One, Mathf.Min(1f, (float)GetProcessDeltaTime() * 8f));

      if (!_isLocal) {
        return;
      }
      // Unity does this in OnLateUpdateView; here OnUpdateView runs after the character moved.
      var look = Input.LookRotation;
      CameraPivot.GlobalBasis = Basis.FromEuler(new Vector3(Mathf.DegToRad(look.X), Mathf.DegToRad(look.Y), 0), EulerOrder.Yxz);
      if (GetViewport().GetCamera3D() is { } camera) {
        camera.GlobalTransform = CameraHandle.GlobalTransform;
      }
    }

    void OnJumped(EventJumped e) {
      if (e.Entity != EntityRef) {
        return;
      }
      JumpSound.Play();
      ScalingRoot.Scale = new Vector3(0.5f, 1.5f, 0.5f);
    }

    void OnLanded(EventLanded e) {
      if (e.Entity != EntityRef) {
        return;
      }
      LandSound.Play();
      ScalingRoot.Scale = new Vector3(1.25f, 0.75f, 1.25f);
    }
  }
}
