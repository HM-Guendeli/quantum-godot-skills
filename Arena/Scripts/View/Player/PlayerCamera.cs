namespace SkillsArena;

using System;
using System.Collections.Generic;
using Godot;
using Photon.Deterministic;
using Quantum;

/// <summary>
/// Orbits the local player's character: zoom, collision with the level (Quantum's static colliders), a shake on damage,
/// and fading the character when the camera is close to it. <see cref="PlayerView"/> updates it after the character
/// moved. Main thread.
/// </summary>
public partial class PlayerCamera : Camera3D {
  [Export] public ViewContext Context;
  [Export] public Vector3 PivotOffset = new(0, 1.6f, 0);
  [ExportGroup("Distance")]
  [Export] public float Distance = 10;
  [Export] public float MinDistance = 5;
  [Export] public float MaxDistance = 20;
  [Export] public float ZoomSensitivity = 1;
  [Export] public float ZoomDamping = 0.15f;
  [ExportGroup("Collision")]
  [Export] public float CollisionRadius = 0.25f;
  [Export] public float CollisionPadding = 0.2f;
  [Export] public float CollisionMinimum = 0.6f;
  [Export] public float ReturnDamping = 0.25f;
  [ExportGroup("Fade")]
  [Export] public float FadeStart = 2;
  [Export] public float FadeHidden = 0.9f;
  [ExportGroup("Shake")]
  [Export] public float ShakeFrequency = 25;
  [Export] public float DamageShake = 0.08f;
  [Export] public float DamageShakeTime = 0.3f;

  /// <summary>Damage below this part of the maximum health does not shake the camera.</summary>
  [Export] public float DamageMinRatio = 0.02f;

  /// <summary>Damage of this part of the maximum health shakes it at full strength.</summary>
  [Export] public float DamageFullRatio = 0.1f;

  readonly FastNoiseLite _noise = new() { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Frequency = 1, FractalType = FastNoiseLite.FractalTypeEnum.None };
  readonly List<GeometryInstance3D> _fadeMeshes = new();
  PlayerView _fadeTarget;
  float _fadeAlpha = 1;
  float _targetDistance;
  float _currentDistance;
  float _zoomVelocity;
  float _shakeStrength;
  float _shakeDuration;
  float _shakeTime;
  IDisposable _damageSubscription;

  public override void _EnterTree() {
    _damageSubscription = QuantumEvent.SubscribeManual<EventDamage>(OnDamage);
  }

  public override void _ExitTree() {
    _damageSubscription?.Dispose();
    _damageSubscription = null;
  }

  public override void _Ready() {
    _targetDistance = Mathf.Clamp(Distance, MinDistance, MaxDistance);
    _currentDistance = _targetDistance;
  }

  /// <summary>Shakes the camera, unless a stronger shake is running.</summary>
  public void Shake(float strength, float duration) {
    if (strength < ShakeStrength()) {
      return;
    }
    _shakeStrength = strength;
    _shakeDuration = duration;
    _shakeTime = 0;
  }

  /// <summary>Follows the character. Call it after the character moved.</summary>
  internal void UpdateView() {
    var view = Context.LocalPlayerView;
    if (view == null) {
      return;
    }
    var deltaTime = (float)GetProcessDeltaTime();
    var look = Context.PlayerInput.LookRotation;
    // The direction of the look rotation is +z; a Godot camera looks along its -z.
    var rotation = Basis.FromEuler(new Vector3(Mathf.DegToRad(look.X), Mathf.DegToRad(look.Y), 0), EulerOrder.Yxz);
    var basis = rotation * new Basis(Vector3.Up, Mathf.Pi);
    var pivot = view.Root.GlobalPosition + PivotOffset;

    UpdateDistance(AllowedDistance(view.PredictedFrame, pivot, basis.Z), deltaTime);
    GlobalTransform = new Godot.Transform3D(basis, pivot + basis.Z * _currentDistance + UpdateShake(basis, deltaTime));
    UpdateFade(view);
  }

  void OnDamage(EventDamage damage) {
    var frame = Context.PredictedFrame;
    if (frame == null || damage.Game != Context.Game || damage.Entity != Context.LocalPlayerEntity || damage.Applied <= 0
        || !frame.TryGet(damage.Entity, out Attributes attributes) || attributes.MaxHealth <= 0) {
      return;
    }
    var ratio = (damage.Applied / attributes.MaxHealth).AsFloat;
    if (ratio >= DamageMinRatio) {
      Shake(DamageShake * Mathf.Min(1, ratio / DamageFullRatio), DamageShakeTime);
    }
  }

  void UpdateDistance(float allowed, float deltaTime) {
    _targetDistance = Mathf.Clamp(_targetDistance - Context.PlayerInput.ReadZoom(deltaTime) * ZoomSensitivity, MinDistance, MaxDistance);
    var distance = Mathf.Min(_targetDistance, allowed);
    if (distance < _currentDistance && allowed < _targetDistance) {
      // Never behind a wall, not even for a frame.
      _currentDistance = distance;
      _zoomVelocity = 0;
      return;
    }
    var isReturning = allowed < _targetDistance || _currentDistance < _targetDistance - 0.01f;
    _currentDistance = ViewMath.SmoothDamp(_currentDistance, distance, ref _zoomVelocity, isReturning ? ReturnDamping : ZoomDamping, deltaTime);
  }

  float AllowedDistance(Frame frame, Vector3 pivot, Vector3 back) {
    if (frame == null) {
      return _targetDistance;
    }
    var length = _targetDistance + CollisionPadding;
    var hit = frame.Physics3D.ShapeCast(GodotSpace.ToQuantum(pivot), FPQuaternion.Identity,
      Quantum.Shape3D.CreateSphere(FP.FromFloat_UNSAFE(CollisionRadius)), GodotSpace.ToQuantum(back * length), -1,
      QueryOptions.HitStatics | QueryOptions.ComputeDetailedInfo);
    if (!hit.HasValue || hit.Value.CastDistanceNormalized <= 0) {
      return _targetDistance;
    }
    var allowed = hit.Value.CastDistanceNormalized.AsFloat * length - CollisionPadding;
    return Mathf.Max(CollisionMinimum, Mathf.Min(_targetDistance, allowed));
  }

  Vector3 UpdateShake(Basis basis, float deltaTime) {
    var strength = ShakeStrength();
    if (strength <= 0) {
      return Vector3.Zero;
    }
    _shakeTime += deltaTime;
    var time = _shakeTime * ShakeFrequency;
    return (basis.X * _noise.GetNoise2D(time, 0.3f) + basis.Y * _noise.GetNoise2D(0.7f, time)) * strength;
  }

  float ShakeStrength() {
    if (_shakeTime >= _shakeDuration) {
      return 0;
    }
    var fade = 1 - _shakeTime / _shakeDuration;
    return _shakeStrength * fade * fade;
  }

  void UpdateFade(PlayerView view) {
    if (view != _fadeTarget) {
      // The meshes of the previous character are freed with it.
      _fadeTarget = view;
      _fadeAlpha = 1;
      _fadeMeshes.Clear();
      foreach (var node in view.Model.FindChildren("*", nameof(GeometryInstance3D), owned: false)) {
        _fadeMeshes.Add((GeometryInstance3D)node);
      }
    }
    var alpha = ViewMath.InverseLerp01(FadeHidden, FadeStart, _currentDistance);
    if (Mathf.IsEqualApprox(alpha, _fadeAlpha)) {
      return;
    }
    _fadeAlpha = alpha;
    foreach (var mesh in _fadeMeshes) {
      mesh.Transparency = 1 - alpha;
    }
  }
}
