namespace SkillsArena;

using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// Plays the mage in <c>Arena/Scenes/CharacterTest.tscn</c> through its input actions and checks what the character, the
/// camera and the animations do: movement, look, strafe, jump, trigger clips, active clips, aiming and canceling.
/// <code>godot --headless --path . res://Arena/Checks/CharacterCheck.tscn</code>
/// The exit code is 0 when everything passed. With a window, <c>-- --shots=&lt;folder&gt;</c> saves a picture of each step;
/// the aiming then follows the real mouse, and its checks can fail.
/// </summary>
public partial class CharacterCheck : Node {
  /// <summary>FlameLance: winds up, then channels for three seconds. It needs a standing character.</summary>
  const long ChannelSkill = 278121630369819824;

  int _errors;
  int _shots;
  string _shotFolder;
  ViewContext _context;
  PlayerAnimator _animator;

  Vector3 Position => _context.LocalPlayerTransform.GlobalPosition;
  Camera3D Camera => _context.PlayerCamera;

  public override async void _Ready() {
    const string shotArgument = "--shots=";
    _shotFolder = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(shotArgument, StringComparison.Ordinal))?[shotArgument.Length..];
    try {
      _context = ViewContext.Find(this);
      Check(await Until(() => _context.LocalPlayerView != null, 10), "the local player has a character");
      _animator = _context.LocalPlayerTransform.GetNode<PlayerAnimator>("Animator");
      _context.PlayerInput.LookSensitivity = default;   // with a window, the real mouse would turn the camera
      await Wait(1);
      await CheckMovement();
      await CheckSkills();
      await CheckActiveClip();
      await CheckAiming();
      await CheckDeathClip();
    } catch (Exception e) {
      Check(false, e.ToString());
    }
    GD.Print($"CharacterCheck: {_errors} errors");
    GetTree().Quit(_errors == 0 ? 0 : 1);
  }

  async Task CheckMovement() {
    Check(_animator.State == "Idle", "the character stands");
    await Shot("idle");

    var start = Position;
    Press(ArenaActions.MoveForward);
    await Wait(0.8f);
    var forward = Position - start;
    Check(forward.Z > 3 && Mathf.Abs(forward.X) < 0.1f, $"forward goes along the look direction: {forward}");
    Check(_animator.State == "Move", $"it runs: {_animator.State}");
    Check(Camera.IsPositionInFrustum(Position), "the camera sees the character");
    Check(Camera.GlobalPosition.Z < Position.Z - 5, "the camera is behind it");
    await Shot("run");
    Release(ArenaActions.MoveForward);
    await Wait(0.4f);
    Check(_animator.State == "Idle", $"it stops: {_animator.State}");

    start = Position;
    Press(ArenaActions.MoveRight);
    await Wait(0.5f);
    Check((Position - start).Dot(Camera.GlobalBasis.X) > 1.5f, "right goes to the right of the screen");
    Release(ArenaActions.MoveRight);

    var yaw = _context.PlayerInput.LookRotation.Y;
    Press(ArenaActions.LookRight);
    await Wait(0.3f);
    Release(ArenaActions.LookRight);
    await Wait(0.1f);
    Check(_context.PlayerInput.LookRotation.Y < yaw - 20, "looking right turns the camera right");
    start = Position;
    Press(ArenaActions.MoveForward);
    await Wait(0.4f);
    Check((Position - start).Normalized().Dot(-Camera.GlobalBasis.Z.Slide(Vector3.Up).Normalized()) > 0.95f, "forward follows the camera");
    Release(ArenaActions.MoveForward);

    Press(ArenaActions.Strafe);
    Press(ArenaActions.MoveRight);
    await Wait(0.5f);
    var facing = _context.LocalPlayerTransform.GlobalBasis.Z;
    Check(facing.Dot(-Camera.GlobalBasis.Z.Slide(Vector3.Up).Normalized()) > 0.98f, "strafing keeps facing the look direction");
    var blend = _animator.Tree.Get("parameters/Base/Move/Direction/blend_position").AsVector2();
    Check(blend.X > 0.9f, $"strafing right plays the right clip: {blend}");
    await Shot("strafe-right");
    Release(ArenaActions.MoveRight);
    Release(ArenaActions.Strafe);
    await Wait(0.4f);

    var floor = Position.Y;
    Press(ArenaActions.Jump);
    Check(await Until(() => _animator.State == "JumpStart", 0.5f), "it jumps");
    Release(ArenaActions.Jump);
    Check(await Until(() => _animator.State == "JumpAir", 0.5f), "it is in the air");
    Check(Position.Y > floor + 1, $"it is {Position.Y - floor} m high");
    await Shot("jump");
    Check(await Until(() => _animator.State == "JumpLand", 2), "it lands");
    Check(await Until(() => _animator.State == "Idle", 1), "it stands again");
  }

  async Task CheckSkills() {
    // Instant: plays its trigger clip once.
    var slash = Slot("Slash-Skill");
    var hand = HandHeight();
    await PressSkill(slash);
    Check(_animator.PlayingClip == "Melee_1H_Attack_Slice_Horizontal", $"Slash plays its trigger clip: {_animator.PlayingClip}");
    await Wait(0.35f);
    Check(_animator.SkillWeight > 0.99f, "the clip is fully visible");
    Check(Mathf.Abs(HandHeight() - hand) > 0.05f, $"the clip moves the hand: {hand} to {HandHeight()}");
    await Shot("slash");
    Check(await Until(() => _animator.PlayingClip == null && _animator.SkillWeight <= 0, 2), "the clip ends");

    // While running only the upper body plays the skill.
    await UntilReady(slash);
    Press(ArenaActions.MoveBack);
    await Wait(0.5f);
    await PressSkill(slash);
    await Wait(0.3f);
    Check(_animator.PlayingClip != null && Weight("UpperBody") > 0.99f && Weight("FullBody") < 0.01f, "the legs run on during a skill");
    await Shot("slash-running");
    Release(ArenaActions.MoveBack);
    await Wait(1);

    // Winds up for a second in a looping clip, which stops with the activation.
    await PressSkill(Slot("Mend-Skill"));
    Check(_animator.PlayingClip == "Ranged_Magic_Spellcasting", $"Mend plays its wind-up clip: {_animator.PlayingClip}");
    await Wait(0.7f);
    Check(_animator.PlayingClip == "Ranged_Magic_Spellcasting", "the wind-up lasts as long as the activation");
    await Shot("mend");
    Check(await Until(() => _animator.PlayingClip == null, 0.6f), "the wind-up stops with the activation");
  }

  async Task CheckActiveClip() {
    // Instead of one of the mage's own skills. Swapping it out and in again also resets its cooldown.
    var slot = Slot("Blight-Skill");
    var own = ConfigInSlot(slot);
    var config = _context.PredictedFrame.FindAsset(new AssetRef<SkillConfig>(new AssetGuid(ChannelSkill)));
    await Replace(slot, config);

    // Its two clips are the same: the clip goes on through the activation, until the end of the channel.
    await PressSkill(slot);
    await Wait(0.8f);
    Check(SkillCast.TryGet(_context.PredictedFrame, _context.LocalPlayerEntity, out var cast) && cast.Remaining > 1, "it channels");
    Check(_animator.PlayingClip == config.ActiveAnimation && _animator.SkillWeight > 0.99f, $"its clip plays during the channel: {_animator.PlayingClip}");
    await Shot("channel");
    Key(Godot.Key.Escape);
    Check(await Until(() => _animator.PlayingClip == null, 0.5f), "Escape cancels the channel");
    Check(!IsMenuOpen(), "and does not open the menu");

    // The Arena has no skill with two different clips. The clip name is view data, so this changes no simulation.
    var original = config.ActiveAnimation;
    config.ActiveAnimation = "Ranged_Magic_Spellcasting";
    await Replace(slot, own);
    await Replace(slot, config);
    await PressSkill(slot);
    Check(_animator.PlayingClip == original, "the trigger clip plays first");
    Check(await Until(() => _animator.PlayingClip == config.ActiveAnimation, 1), "the active clip starts with the activation");
    await Wait(0.4f);
    Check(_animator.Tree.Get("parameters/FullMix/blend_amount").AsSingle() > 0.99f, "the active clip replaces the trigger clip");
    await Shot("active");
    Key(Godot.Key.Escape);
    await Wait(0.5f);
    config.ActiveAnimation = original;
  }

  async Task Replace(int slot, SkillConfig config) {
    _context.Game.AddCommand(new ReplaceSkillCommand { Skill = SkillInSlot(slot), Config = config });
    Check(await Until(() => ConfigInSlot(slot) == config, 1), $"slot {slot + 1} has {config.Path.GetFile()}");
  }

  /// <summary>Presses the key of a skill once it is ready, and waits for its clip.</summary>
  async Task PressSkill(int slot) {
    await UntilReady(slot);
    await Until(() => _animator.PlayingClip == null, 2);
    Press(ArenaActions.Skills[slot]);
    await Until(() => _animator.PlayingClip != null, 0.5f);
    Release(ArenaActions.Skills[slot]);
  }

  async Task UntilReady(int slot) {
    Check(await Until(() => Readiness(slot) == SkillResult.Success, 6), $"{ConfigInSlot(slot).Path.GetFile()} is ready: {(int)Readiness(slot)}");
  }

  unsafe SkillResult Readiness(int slot) {
    var frame = _context.PredictedFrame;
    return frame.Unsafe.GetPointer<Quantum.Skills>(_context.LocalPlayerEntity)->CanActivateSkill(frame, SkillInSlot(slot), true);
  }

  int Slot(string skill) => Enumerable.Range(0, ArenaActions.SkillCount).First(i => ConfigInSlot(i)?.Path.GetFile() == skill);

  async Task CheckAiming() {
    var slot = Enumerable.Range(0, ArenaActions.SkillCount).First(i => ConfigInSlot(i) is { } c && c.Conditions.Any(x => x is AimRangeCondition));
    var aiming = _context.PlayerAiming;
    await UntilReady(slot);
    Press(ArenaActions.Skills[slot]);
    Check(await Until(() => aiming.IsAiming, 0.5f), $"slot {slot + 1} aims");
    Release(ArenaActions.Skills[slot]);

    var target = Position + _context.LocalPlayerTransform.GlobalBasis.Z * 4;
    target.Y = 0;
    var mouse = GetViewport().GetScreenTransform() * Camera.UnprojectPosition(target);
    Godot.Input.ParseInputEvent(new InputEventMouseMotion { Position = mouse, GlobalPosition = mouse });
    await Wait(0.2f);
    var indicator = aiming.GetChildOrNull<Node3D>(0);
    Check(indicator is { Visible: true } && indicator.GlobalPosition.DistanceTo(target) < 0.3f, $"the indicator is at {indicator?.GlobalPosition}, not at {target}");
    await Shot("aim");
    Key(Godot.Key.Escape);
    await Wait(0.1f);
    Check(!aiming.IsAiming && !IsMenuOpen(), "Escape stops aiming and does not open the menu");

    Press(ArenaActions.Skills[slot]);
    await Until(() => aiming.IsAiming, 0.5f);
    Release(ArenaActions.Skills[slot]);
    foreach (var pressed in new[] { true, false }) {
      Godot.Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = mouse, GlobalPosition = mouse });
      await Wait(0.05f);
    }
    var skill = SkillInSlot(slot);
    Check(!aiming.IsAiming, "a click confirms the position");
    Check(await Until(() => _animator.PlayingClip == ConfigInSlot(slot).TriggerAnimation, 0.5f), "the aimed skill starts");
    Check(AimPosition(skill) is { } aim && aim.DistanceTo(target) < 0.3f, $"it is aimed at {AimPosition(skill)}, not at {target}");
    await Wait(1.5f);
  }

  /// <summary>The simulation has no way to kill the player at will: plays the state itself.</summary>
  async Task CheckDeathClip() {
    var skeleton = Skeleton();
    var head = skeleton.FindBone("head");
    var height = skeleton.GetBoneGlobalPose(head).Origin.Y;
    _animator.Tree.Get("parameters/Base/playback").As<AnimationNodeStateMachinePlayback>().Travel("Death");
    await Wait(1.2f);
    Check(skeleton.GetBoneGlobalPose(head).Origin.Y < height * 0.5f, "the death clip lays the character down");
    await Shot("death");
  }

  SkillRef SkillInSlot(int slot) {
    var frame = _context.PredictedFrame;
    var active = frame.ResolveList(frame.Get<Quantum.Skills>(_context.LocalPlayerEntity).Active);
    var index = PlayerInput.FindSkillIndex(active, slot, isStance: false);
    return index >= 0 ? active[index].Reference : default;
  }

  SkillConfig ConfigInSlot(int slot) {
    var frame = _context.PredictedFrame;
    var active = frame.ResolveList(frame.Get<Quantum.Skills>(_context.LocalPlayerEntity).Active);
    var index = PlayerInput.FindSkillIndex(active, slot, isStance: false);
    return index >= 0 ? frame.FindAsset<SkillConfig>(active[index].Config) : null;
  }

  unsafe Vector3? AimPosition(SkillRef skill) {
    return Skill.TryGetSkillData(_context.PredictedFrame, skill, out SkillAim* aim) ? GodotSpace.ToGodot(aim->Position) : null;
  }

  Skeleton3D Skeleton() => (Skeleton3D)_context.LocalPlayerView.Model.FindChild("Skeleton3D", owned: false);

  float HandHeight() {
    var skeleton = Skeleton();
    return skeleton.GetBoneGlobalPose(skeleton.FindBone("hand.r")).Origin.Y;
  }

  float Weight(string node) => _animator.Tree.Get($"parameters/{node}/blend_amount").AsSingle();

  bool IsMenuOpen() => GetTree().GetFirstNodeInGroup(Starter.GameMenu.Group) is Starter.GameMenu { IsOpen: true };

  // Through the event queue, as a device: Input.ActionPress after the frame's _Process is never "just pressed".
  static void Press(StringName action) => Godot.Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true, Strength = 1 });

  static void Release(StringName action) => Godot.Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });

  static void Key(Key key) {
    Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
    Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
  }

  async Task Wait(float seconds) {
    await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
  }

  async Task<bool> Until(Func<bool> condition, float seconds) {
    var end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
    while (!condition()) {
      if (Time.GetTicksMsec() > end) {
        return false;
      }
      await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    return true;
  }

  async Task Shot(string name) {
    if (_shotFolder == null) {
      return;
    }
    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
    GetViewport().GetTexture().GetImage().SavePng($"{_shotFolder}/{++_shots:00}-{name}.png");
  }

  void Check(bool condition, string what) {
    if (condition) {
      GD.Print($"  ok: {what}");
      return;
    }
    ++_errors;
    GD.PushError($"CharacterCheck failed: {what}");
  }
}
