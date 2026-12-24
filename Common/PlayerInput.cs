namespace Starter {
  using Godot;
  using Photon.Deterministic;
  using Quantum;

  /// <summary>
  /// Accumulates the local player's input and passes it to Quantum (the Unity sample's <c>PlayerInput</c>): W, A, S, D
  /// move, the mouse looks, Space jumps, Shift sprints, the left mouse button fires (physical keys, so the game's
  /// <c>project.godot</c> needs no input action). A listener of the player's view (<see cref="IEntityViewListener"/>):
  /// it reads input only for a player of this machine and only while the <see cref="GameMenu"/> is closed, as the Unity
  /// sample reads it only while the cursor is locked.
  /// <para>
  /// The level is the Unity scene mirrored on x, because Godot's coordinates are right-handed and Unity's left-handed
  /// (sample README, "Coordinates"). Mirroring turns a yaw into its negative and the x axis into its negative, so the
  /// input carries the yaw and the x move of the Godot world: the copied systems then play the mirrored game unchanged.
  /// The pitch keeps its sign.
  /// </para>
  /// Main thread: the view's calls, Godot's input and Quantum's input poll all run there.
  /// </summary>
  public partial class PlayerInput : Node, IEntityViewListener {
    /// <summary>Degrees of look rotation per pixel of mouse motion (x: yaw, y: pitch), as the sample's player scene sets.</summary>
    [Export] public Vector2 LookSensitivity = new(0.1f, 0.1f);

    /// <summary>The lowest and highest pitch in degrees (negative looks up).</summary>
    [Export] public Vector2I PitchClamp = new(-30, 70);

    Quantum.Input _input;
    GameMenu _menu;
    bool _active;

    /// <summary>The accumulated look rotation in degrees: x the pitch, y the yaw (of the Godot world).</summary>
    public Vector2 LookRotation => new(_input.LookRotation.X.AsFloat, _input.LookRotation.Y.AsFloat);

    public void OnActivate(QuantumEntityView view, Frame frame) {
      var playerLink = frame.Get<PlayerLink>(view.EntityRef);
      _active = view.Game.PlayerIsLocal(playerLink.PlayerRef);
      if (!_active) {
        return;
      }
      _menu = GetTree().GetFirstNodeInGroup(GameMenu.Group) as GameMenu;
      view.SubscribeCallback((CallbackPollInput callback) => callback.SetInput(_input, DeterministicInputFlags.Repeatable));
      view.SubscribeEvent((EventResetLookRotation e) => _input.LookRotation = e.Look);
    }

    public void OnUpdateView(QuantumEntityView view) {
      if (!_active) {
        return;
      }
      if (!ReadsInput()) {
        _input.MoveDirection = default;
        return;
      }
      // The keys as the Unity sample reads them (x right, y forward), then mirrored on x.
      var move = new Vector2(Axis(Key.A, Key.D), Axis(Key.S, Key.W)).LimitLength(1);
      _input.MoveDirection = new FPVector2(FP.FromFloat_UNSAFE(-move.X), FP.FromFloat_UNSAFE(move.Y));
      _input.Fire = Godot.Input.IsMouseButtonPressed(MouseButton.Left);
      _input.Jump = Godot.Input.IsPhysicalKeyPressed(Key.Space);
      _input.Sprint = Godot.Input.IsPhysicalKeyPressed(Key.Shift);
    }

    public void OnDeactivate(QuantumEntityView view) {
      _active = false;
    }

    public void OnGameChanged(QuantumEntityView view) {
    }

    public override void _UnhandledInput(InputEvent @event) {
      if (!_active || !ReadsInput() || @event is not InputEventMouseMotion motion) {
        return;
      }
      // Godot's mouse y points down: moving the mouse up lowers the pitch (looks up), as in the sample. Moving it right
      // turns right, which is a lower yaw in the mirrored world.
      var delta = new FPVector2(FP.FromFloat_UNSAFE(motion.Relative.Y * LookSensitivity.Y), FP.FromFloat_UNSAFE(-motion.Relative.X * LookSensitivity.X));
      var look = _input.LookRotation + delta;
      look.X = FPMath.Clamp(look.X, PitchClamp.X, PitchClamp.Y);
      _input.LookRotation = look;
    }

    bool ReadsInput() => _menu == null || !_menu.IsOpen;

    static float Axis(Key negative, Key positive) {
      return (Godot.Input.IsPhysicalKeyPressed(positive) ? 1 : 0) - (Godot.Input.IsPhysicalKeyPressed(negative) ? 1 : 0);
    }
  }
}
