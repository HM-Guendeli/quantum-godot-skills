namespace SkillsArena;

using System.Collections.Generic;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// Animates an Arena character with <c>Arena/Animations/PlayerAnimations.tres</c>:
/// <list type="bullet">
/// <item><c>Base</c>, a state machine: idle, move, jump and death, from the predicted frame.</item>
/// <item><c>FullBody</c>, then <c>UpperBody</c> (only the bones from the spine up): the clips of the current skill, the
/// trigger clip mixed with the active clip. While the character runs, the upper body plays the skill and the legs run.</item>
/// </list>
/// The skills name their clips in <c>SkillConfig.TriggerAnimation</c> and <c>ActiveAnimation</c>, without the library.
/// This script keeps the time of the skill clips and seeks both branches to it, so they stay equal and a mispredicted
/// skill can resume in the middle. Main thread.
/// </summary>
public unsafe partial class PlayerAnimator : Node, IEntityViewListener {
  // Transition times of the state machine, as in the tree: no other transition starts before one has ended.
  const float LongestFade = 0.25f;

  // Seconds of one cycle: clip length / speed of the clip in the blend trees of Unity's controller, in walk and run.
  const float WalkForward = 1.0667f, WalkBack = 1.0667f / 1.0875f, WalkSide = 0.8f / 0.193764f;
  const float RunForward = 0.8f, RunBack = 1.0667f / 4.125f, RunSide = 0.8f / 0.734967f;

  static readonly StringName Playback = "parameters/Base/playback";
  static readonly StringName MoveDirection = "parameters/Base/Move/Direction/blend_position";
  static readonly StringName MoveSpeed = "parameters/Base/Move/Direction/Forward/blend_position";
  static readonly StringName MoveRate = "parameters/Base/Move/Rate/scale";
  static readonly StringName[] BodyWeight = { "parameters/FullBody/blend_amount", "parameters/UpperBody/blend_amount" };
  static readonly StringName[] ActiveWeight = { "parameters/FullMix/blend_amount", "parameters/UpperMix/blend_amount" };
  static readonly StringName[] TriggerSeek = { "parameters/FullTriggerSeek/seek_request", "parameters/UpperTriggerSeek/seek_request" };
  static readonly StringName[] ActiveSeek = { "parameters/FullActiveSeek/seek_request", "parameters/UpperActiveSeek/seek_request" };
  static readonly StringName[] TriggerNodes = { "FullTrigger", "UpperTrigger" };
  static readonly StringName[] ActiveNodes = { "FullActive", "UpperActive" };

  static readonly StringName Idle = "Idle";
  static readonly StringName Move = "Move";
  static readonly StringName JumpStart = "JumpStart";
  static readonly StringName JumpAir = "JumpAir";
  static readonly StringName JumpLand = "JumpLand";
  static readonly StringName Death = "Death";

  [Export] public AnimationTree Tree;
  [Export] public AnimationPlayer Player;
  [Export] public SkillsView Skills;

  [ExportGroup("Movement")]
  [Export] public float WalkSpeed = 1;
  [Export] public float RunSpeed = 4;
  [Export] public float MinPlaybackSpeed = 0.25f;
  [Export] public float MaxPlaybackSpeed = 2;
  [Export] public float PlaybackMultiplier = 1;
  [Export] public float SpeedDamping = 0.1f;
  [Export] public float DirectionDamping = 0.05f;

  [ExportGroup("Skills")]
  [Export] public float SkillFadeIn = 0.08f;
  [Export] public float SkillFadeOut = 0.25f;

  /// <summary>From this speed on, the legs begin to keep running during a skill.</summary>
  [Export] public float UpperBodyFromSpeed = 0.2f;

  /// <summary>From this speed on, only the upper body plays the skill.</summary>
  [Export] public float UpperBodyToSpeed = 1;

  readonly Dictionary<string, StringName> _clips = new();
  AnimationNodeStateMachinePlayback _playback;
  AnimationNodeBlendTree _tree;
  QuantumEntityView _view;

  StringName _state = Idle;
  float _stateTime;
  float _speed;
  float _speedVelocity;
  Vector2 _direction;

  Clip _trigger;
  Clip _active;
  float _triggerTime;
  float _activeTime;
  SkillRef _activeSkill;
  EventKey _activeEvent;
  bool _isSkillPlaying;
  bool _isActivated;
  bool _isReleased;
  float _skillWeight;
  float _activeWeight;

  /// <summary>The state of the base layer, for checks and debugging.</summary>
  public StringName State => _state;

  /// <summary>The skill clip that is playing (the active clip once it has started), or null.</summary>
  public string PlayingClip => !_isSkillPlaying ? null : _isActivated ? _active.Name : _trigger.Name;

  /// <summary>How much of the pose the skill clips are, from 0 to 1.</summary>
  public float SkillWeight => _skillWeight;

  public override void _Ready() {
    foreach (var library in Player.GetAnimationLibraryList()) {
      foreach (var name in Player.GetAnimationLibrary(library).GetAnimationList()) {
        _clips.TryAdd(name, $"{library}/{name}");
      }
    }
    // The clip names of the skill nodes change, so every character needs its own tree.
    _tree = (AnimationNodeBlendTree)Tree.TreeRoot.Duplicate(true);
    Tree.TreeRoot = _tree;
    Tree.Active = true;
    _playback = Tree.Get(Playback).As<AnimationNodeStateMachinePlayback>();

    Skills.SkillTriggered += OnSkillTriggered;
    Skills.SkillActivated += OnSkillActivated;
    Skills.SkillDeactivated += OnSkillDeactivated;
    Skills.SkillInterrupted += (key, phase, skill, config, _) => OnSkillDeactivated(key, phase, skill, config);
  }

  public void OnActivate(QuantumEntityView view, Frame frame) {
    _view = view;
    _speed = _speedVelocity = 0;
    _direction = default;
    _activeSkill = default;
    _activeEvent = default;
    _isSkillPlaying = _isActivated = _isReleased = false;
    _skillWeight = _activeWeight = 0;
    _state = Idle;
    _stateTime = LongestFade;
    _playback.Start(Idle);
  }

  public void OnDeactivate(QuantumEntityView view) {
    _view = null;
  }

  public void OnGameChanged(QuantumEntityView view) {
  }

  public void OnUpdateView(QuantumEntityView view) {
    var deltaTime = (float)GetProcessDeltaTime();
    UpdateMovement(view.PredictedFrame, deltaTime);
    UpdateSkill(deltaTime);
  }

  /// <summary>Plays the clips of a skill. <paramref name="active"/> starts with the skill's activation and may be null.</summary>
  public void PlaySkill(string trigger, string active) {
    var clip = GetClip(trigger);
    if (clip.Name == null) {
      return;
    }
    _trigger = clip;
    _active = GetClip(active);
    _triggerTime = _activeTime = 0;
    for (var i = 0; i < TriggerNodes.Length; ++i) {
      ((AnimationNodeAnimation)_tree.GetNode(TriggerNodes[i])).Animation = _trigger.Path;
      if (_active.Name != null) {
        ((AnimationNodeAnimation)_tree.GetNode(ActiveNodes[i])).Animation = _active.Path;
      }
    }
    _isSkillPlaying = true;
    _isActivated = _isReleased = false;
    _activeWeight = 0;
  }

  /// <summary>Fades the skill clips out.</summary>
  public void StopSkill() {
    _isSkillPlaying = false;
    _isActivated = false;
  }

  void OnSkillTriggered(EventKey key, EEventPhase phase, SkillRef skill, SkillConfig config) {
    if (phase == EEventPhase.Predicted) {
      PlayTrigger(key, skill, config);
    } else if (phase == EEventPhase.Canceled && key.Equals(_activeEvent)) {
      Stop(_activeSkill);
    }
  }

  void OnSkillActivated(EventKey key, EEventPhase phase, SkillRef skill, SkillConfig config) {
    if (phase == EEventPhase.Predicted) {
      PlayActive(skill);
    } else if (phase == EEventPhase.Canceled) {
      Resume(skill, config);
    }
  }

  void OnSkillDeactivated(EventKey key, EEventPhase phase, SkillRef skill, SkillConfig config) {
    if (phase == EEventPhase.Predicted) {
      Stop(skill);
    } else if (phase == EEventPhase.Canceled) {
      Resume(skill, config);
    }
  }

  void PlayTrigger(EventKey key, SkillRef skill, SkillConfig config) {
    if (string.IsNullOrEmpty(config.TriggerAnimation)) {
      return;
    }
    var isHeld = IsHeld(config);
    if (!isHeld && _activeSkill.IsValid && !_activeSkill.Equals(skill)) {
      return;   // an instant skill does not interrupt a cast
    }
    PlaySkill(config.TriggerAnimation, config.ActiveAnimation);
    _activeSkill = isHeld ? skill : default;
    _activeEvent = key;
    _isReleased = !isHeld;
  }

  void PlayActive(SkillRef skill) {
    if (!_isSkillPlaying || !skill.Equals(_activeSkill)) {
      return;
    }
    if (_active.Name == null) {
      // The wind-up is over: a clip that ends plays to its end, a looping one stops.
      _activeSkill = default;
      _isReleased = true;
      _isSkillPlaying = !_trigger.Loops;
    } else if (_active.Name != _trigger.Name) {
      _isActivated = true;
      _activeTime = 0;
    }
  }

  /// <summary>Continues the clip where the skill is, after the event that stopped or switched it was mispredicted.</summary>
  void Resume(SkillRef skillRef, SkillConfig config) {
    if (string.IsNullOrEmpty(config.TriggerAnimation) || !IsHeld(config) || _activeSkill.IsValid && !_activeSkill.Equals(skillRef)) {
      return;
    }
    var frame = _view?.PredictedFrame;
    if (frame == null || !frame.Unsafe.TryGetPointer(_view.EntityRef, out Quantum.Skills* skills)
        || !skills->TryGetSkill(frame, skillRef, out Skill* skill)) {
      return;
    }
    var hasActive = !string.IsNullOrEmpty(config.ActiveAnimation);
    var time = skill->StateTime.AsFloat;
    if (skill->State == ESkillState.Activating || skill->State == ESkillState.Active && config.ActiveAnimation == config.TriggerAnimation) {
      PlaySkill(config.TriggerAnimation, config.ActiveAnimation);
      _triggerTime = time;
    } else if (skill->State == ESkillState.Active && hasActive) {
      PlaySkill(config.TriggerAnimation, config.ActiveAnimation);
      _activeTime = time;
      _isActivated = _active.Name != null;
      _activeWeight = _isActivated ? 1 : 0;
    } else {
      return;
    }
    _activeSkill = skillRef;
    _activeEvent = default;
  }

  void Stop(SkillRef skill) {
    if (!skill.Equals(_activeSkill)) {
      return;
    }
    _activeEvent = default;
    _activeSkill = default;
    StopSkill();
  }

  /// <summary>Whether the skill's clip belongs to a wind-up or a channel, which ends with the skill.</summary>
  static bool IsHeld(SkillConfig config) => config.ActivationTime > 0 || !string.IsNullOrEmpty(config.ActiveAnimation);

  void UpdateMovement(Frame frame, float deltaTime) {
    if (frame == null) {
      return;
    }
    var entity = _view.EntityRef;
    var isAlive = !frame.TryGet(entity, out Attributes attributes) || attributes.IsAlive;
    var isGrounded = true;
    if (frame.TryGet(entity, out ArenaMovement movement) && frame.TryGet(entity, out Quantum.PhysicsBody3D body)) {
      isGrounded = movement.IsGrounded;
      var velocity = GodotSpace.ToGodot(body.Velocity);
      velocity.Y = 0;
      _speed = ViewMath.SmoothDamp(_speed, velocity.Length(), ref _speedVelocity, SpeedDamping, deltaTime);

      // Seen from behind, the character's right is -x: Godot's coordinates are right-handed.
      var local = _view.GetNode<Node3D>(_view.Target).GlobalBasis.Orthonormalized().Inverse() * velocity.Normalized();
      var blend = DirectionDamping > 0 ? 1 - Mathf.Exp(-deltaTime / DirectionDamping) : 1;
      _direction = _direction.Lerp(new Vector2(-local.X, local.Z), blend);

      var reference = Mathf.Clamp(_speed, WalkSpeed, RunSpeed);
      var scale = Mathf.Clamp(_speed / reference, MinPlaybackSpeed, MaxPlaybackSpeed) * PlaybackMultiplier;
      Tree.Set(MoveDirection, _direction);
      Tree.Set(MoveSpeed, reference);
      Tree.Set(MoveRate, scale / CycleDuration(reference));
    }
    UpdateState(isAlive, isGrounded, deltaTime);
  }

  /// <summary>Seconds of one step cycle at this speed and direction. The clips of the tree take one second each, so the feet of blended clips stay in step.</summary>
  float CycleDuration(float speed) {
    var side = Mathf.Abs(_direction.X);
    var total = side + Mathf.Abs(_direction.Y);
    if (total > 0.001f) {
      side /= total;
    }
    var isForward = _direction.Y >= 0;
    var walk = Mathf.Lerp(isForward ? WalkForward : WalkBack, WalkSide, side);
    var run = Mathf.Lerp(isForward ? RunForward : RunBack, RunSide, side);
    return Mathf.Lerp(walk, run, ViewMath.InverseLerp01(WalkSpeed, RunSpeed, speed));
  }

  void UpdateState(bool isAlive, bool isGrounded, float deltaTime) {
    _stateTime += deltaTime;
    var next = NextState(isAlive, isGrounded);
    if (next != _state) {
      _state = next;
      _stateTime = 0;
      _playback.Travel(next);
    }
  }

  /// <summary>The transitions of Unity's animator controller. Their fades are in the tree.</summary>
  StringName NextState(bool isAlive, bool isGrounded) {
    if (!isAlive) {
      return Death;
    }
    if (_state == Death) {
      return Idle;
    }
    if (_state == JumpStart) {
      return isGrounded && _stateTime > 0.05f ? JumpLand : _stateTime >= 0.15f ? JumpAir : JumpStart;
    }
    if (_state == JumpAir) {
      return isGrounded ? JumpLand : JumpAir;
    }
    if (_state == JumpLand && _stateTime < 0.2f) {
      return JumpLand;
    }
    if (!isGrounded) {
      return _state == JumpLand ? Idle : JumpStart;
    }
    return _speed > (_state == Move ? 0.1f : 0.15f) ? Move : Idle;
  }

  void UpdateSkill(float deltaTime) {
    if (_isSkillPlaying || _skillWeight > 0) {
      _triggerTime += deltaTime;
      _activeTime += deltaTime;
      if (_isSkillPlaying && _isReleased && _triggerTime >= _trigger.Length) {
        _isSkillPlaying = false;
      }
      if (_isSkillPlaying && _isActivated) {
        _activeWeight = Mathf.MoveToward(_activeWeight, 1, deltaTime / Mathf.Max(SkillFadeOut, 0.01f));
      }
    }

    _skillWeight = Mathf.MoveToward(_skillWeight, _isSkillPlaying ? 1 : 0, deltaTime / Mathf.Max(_isSkillPlaying ? SkillFadeIn : SkillFadeOut, 0.01f));
    var upperBody = ViewMath.InverseLerp01(UpperBodyFromSpeed, UpperBodyToSpeed, _speed);
    Tree.Set(BodyWeight[0], _skillWeight * (1 - upperBody));
    Tree.Set(BodyWeight[1], _skillWeight * upperBody);
    if (_skillWeight <= 0) {
      return;
    }
    for (var i = 0; i < TriggerSeek.Length; ++i) {
      Tree.Set(TriggerSeek[i], _trigger.At(_triggerTime));
      Tree.Set(ActiveWeight[i], _activeWeight);
      if (_activeWeight > 0) {
        Tree.Set(ActiveSeek[i], _active.At(_activeTime));
      }
    }
  }

  Clip GetClip(string name) {
    if (string.IsNullOrEmpty(name)) {
      return default;
    }
    if (!_clips.TryGetValue(name, out var path)) {
      Log.Error($"{nameof(PlayerAnimator)}: the animation libraries have no clip \"{name}\".");
      return default;
    }
    var animation = Player.GetAnimation(path);
    return new Clip { Name = name, Path = path, Length = (float)animation.Length, Loops = animation.LoopMode != Animation.LoopModeEnum.None };
  }

  struct Clip {
    public string Name;
    public StringName Path;
    public float Length;
    public bool Loops;

    /// <summary>The position in the clip after this time.</summary>
    public readonly float At(float time) => Loops && Length > 0 ? time % Length : Mathf.Min(time, Length);
  }
}
