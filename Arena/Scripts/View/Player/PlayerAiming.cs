namespace SkillsArena;

using System;
using Godot;
using Photon.Deterministic;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// Lets the player pick the position of a skill with an <see cref="AimRangeCondition"/>: frees the mouse, shows the
/// indicator on the ground and sends the skill with the clicked position. With a gamepad the skill goes to a position in
/// front of the character. The ground is Quantum's static colliders, so the level needs no Godot physics. Main thread.
/// </summary>
public unsafe partial class PlayerAiming : Node {
  static readonly StringName BaseColor = "base_color";
  static readonly StringName EdgeColor = "edge_color";

  [Export] public ViewContext Context;

  /// <summary>Its root is a <see cref="GeometryInstance3D"/> with the instance shader parameter <c>color</c>.</summary>
  [Export] public PackedScene IndicatorScene;
  [Export] public Color InRangeColor = new(0.35f, 1.0f, 0.45f);
  [Export] public Color OutOfRangeColor = new(1.0f, 0.3f, 0.25f);

  /// <summary>The radius of the ring in the indicator's material, as a part of the mesh.</summary>
  [Export] public float IndicatorRadius = 0.94f;
  [Export] public float IndicatorHeight = 0.03f;
  [Export] public float MaxRayDistance = 100;

  /// <summary>The smallest y of the normal of a surface that counts as ground.</summary>
  [Export] public float MinGroundNormal = 0.7f;
  [Export] public float FallbackDistance = 6;

  GeometryInstance3D _indicator;
  SkillRef _skill;
  float _range;
  float _radius;
  bool _wasCaptured;
  bool _wasClicked;

  /// <summary>Raised when the skill cannot be used now.</summary>
  public event Action<SkillRef, SkillResult, SkillConfig> Failed;

  /// <summary>Raised when the player clicks a position that is too far away.</summary>
  public event Action OutOfRange;

  public bool IsAiming { get; private set; }

  /// <summary>Whether the skill needs a position.</summary>
  public bool IsAimed(SkillRef skill) => TryGetConfig(skill, out var config) && TryGetRange(config, out _);

  /// <summary>Starts to aim the skill. Returns false if the skill needs no position.</summary>
  public bool Begin(SkillRef skill) {
    if (!TryGetConfig(skill, out var config) || !TryGetRange(config, out var range)) {
      return false;
    }
    var frame = Context.PredictedFrame;
    var result = frame.Unsafe.GetPointer<Skills>(Context.LocalPlayerEntity)->CanActivateSkill(frame, skill, true);
    if (result != SkillResult.Success) {
      Failed?.Invoke(skill, result, config);
      return true;
    }
    if (Context.PlayerInput.IsGamepad) {
      var player = Context.LocalPlayerTransform;
      SendActivate(skill, player.GlobalPosition + player.GlobalBasis.Z * Mathf.Min(range, FallbackDistance));
      return true;
    }

    _skill = skill;
    _range = range;
    _radius = config.AimRadius;
    _wasCaptured = Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured;
    _wasClicked = false;
    IsAiming = true;
    Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Hidden;
    return true;
  }

  /// <summary>Stops aiming and gives the mouse back to the camera.</summary>
  public void Cancel() {
    if (!IsAiming) {
      return;
    }
    Abort();
    Godot.Input.MouseMode = _wasCaptured ? Godot.Input.MouseModeEnum.Captured : Godot.Input.MouseModeEnum.Visible;
  }

  /// <summary>Stops aiming and leaves the mouse as it is, for a menu that already changed it.</summary>
  internal void Abort() {
    IsAiming = false;
    _skill = default;
    if (_indicator != null) {
      _indicator.Visible = false;
    }
  }

  public override void _UnhandledInput(InputEvent @event) {
    if (IsAiming && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) {
      _wasClicked = true;
    }
  }

  public override void _Process(double delta) {
    if (!IsAiming) {
      return;
    }
    var clicked = _wasClicked;
    _wasClicked = false;
    if (!IsAlive() || !IsAimed(_skill)) {
      Cancel();
      return;
    }
    var hasPoint = TryGetGroundPoint(out var point);
    var offset = point - Context.LocalPlayerTransform.GlobalPosition;
    var isInRange = hasPoint && new Vector2(offset.X, offset.Z).Length() <= _range;
    UpdateIndicator(hasPoint, point, isInRange);

    if (!clicked || !hasPoint) {
      return;
    }
    if (!isInRange) {
      OutOfRange?.Invoke();
      return;
    }
    SendActivate(_skill, point);
    Cancel();
  }

  void UpdateIndicator(bool visible, Vector3 point, bool isInRange) {
    if (_indicator == null) {
      _indicator = IndicatorScene.Instantiate<GeometryInstance3D>();
      _indicator.MaterialOverride = (Material)_indicator.MaterialOverride.Duplicate();
      AddChild(_indicator);
    }
    _indicator.Visible = visible;
    if (!visible) {
      return;
    }
    var scale = _radius * 2 / IndicatorRadius;   // the mesh is one meter wide
    _indicator.GlobalTransform = new Godot.Transform3D(Basis.FromScale(new Vector3(scale, 1, scale)), point + Vector3.Up * IndicatorHeight);
    var color = (isInRange ? InRangeColor : OutOfRangeColor).SrgbToLinear();
    var material = (ShaderMaterial)_indicator.MaterialOverride;
    material.SetShaderParameter(BaseColor, color);
    material.SetShaderParameter(EdgeColor, color);
  }

  bool TryGetGroundPoint(out Vector3 point) {
    point = default;
    if (GetViewport().GetCamera3D() is not { } camera) {
      return false;
    }
    var mouse = GetViewport().GetMousePosition();
    var hit = Context.PredictedFrame.Physics3D.Raycast(
      GodotSpace.ToQuantum(camera.ProjectRayOrigin(mouse)), GodotSpace.ToQuantum(camera.ProjectRayNormal(mouse)),
      FP.FromFloat_UNSAFE(MaxRayDistance), -1, QueryOptions.HitStatics | QueryOptions.ComputeDetailedInfo);
    if (!hit.HasValue || hit.Value.Normal.Y.AsFloat < MinGroundNormal) {
      return false;
    }
    point = GodotSpace.ToGodot(hit.Value.Point);
    return true;
  }

  void SendActivate(SkillRef skill, Vector3 position) {
    Context.Game.AddCommand(new ActivateSkillCommand { Skill = skill, Position = GodotSpace.ToQuantum(position) });
  }

  bool IsAlive() {
    var frame = Context.PredictedFrame;
    return frame != null && (!frame.TryGet(Context.LocalPlayerEntity, out Attributes attributes) || attributes.IsAlive);
  }

  bool TryGetConfig(SkillRef skillRef, out SkillConfig config) {
    config = null;
    var frame = Context.PredictedFrame;
    if (frame == null || !frame.Unsafe.TryGetPointer(Context.LocalPlayerEntity, out Skills* skills)
        || !skills->TryGetSkill(frame, skillRef, out Skill* skill)) {
      return false;
    }
    config = frame.FindAsset<SkillConfig>(skill->Config);
    return config != null;
  }

  static bool TryGetRange(SkillConfig config, out float range) {
    foreach (var condition in config.Conditions) {
      if (condition is AimRangeCondition aimRange) {
        range = aimRange.Range.AsFloat;
        return true;
      }
    }
    range = 0;
    return false;
  }
}
