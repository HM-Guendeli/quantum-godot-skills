namespace SkillsArena;

using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// A particle system with the behavior of Unity's, for the effects of the sample. It is simulated here and not with
/// <see cref="GpuParticles3D"/> because the effects use timed bursts, stretched billboards, orbital velocity, trails,
/// emission per distance and a fade-out of the living particles; a system has 200 particles at most.
/// It starts when it becomes visible and is cleared when it is hidden, as an activated Unity object. Positions are
/// Unity's numbers, as the level does (<c>SKILLS_PORT_PLAN.md</c>, M5 notes). Main thread; it runs after everything else that moves in a frame.
/// </summary>
[GlobalClass]
public partial class VfxParticles : Node3D, IVfxParticles {
  public enum EShape { Sphere, Hemisphere, Cone, Box, Circle }

  public enum ERender {
    /// <summary>Faces the camera.</summary>
    Billboard,
    /// <summary>Faces the camera and is stretched against the velocity.</summary>
    Stretched,
    /// <summary>Lies on the ground.</summary>
    Horizontal,
    Mesh,
    /// <summary>Only the trails are visible.</summary>
    None,
  }

  public enum EScaling {
    /// <summary>The scales of all parents apply.</summary>
    Hierarchy,
    /// <summary>Only the scale of this node applies.</summary>
    Local,
    /// <summary>The scales of all parents apply to the emitter's shape, not to the particles.</summary>
    Shape,
  }

  const float MaxStep = 1 / 30f;
  const int LutSize = 64;

  [ExportGroup("Main")]
  [Export] public float Duration = 1;
  [Export] public bool Looping;
  [Export] public float StartDelay;
  /// <summary>The particles stay behind in the world. Otherwise they move with the node.</summary>
  [Export] public bool WorldSpace = true;
  [Export] public EScaling Scaling = EScaling.Local;
  [Export] public int MaxParticles = 200;
  /// <summary>Gravity as a multiple of 9.81 m/s², negative to rise.</summary>
  [Export] public float Gravity;

  // A Vector2 is a range that each particle picks a value from.
  [ExportGroup("Start")]
  [Export] public Vector2 Lifetime = Vector2.One;
  [Export] public Vector2 Speed;
  [Export] public Vector2 Size = Vector2.One;
  /// <summary>The height of a billboard as a multiple of its width.</summary>
  [Export] public float StretchY = 1;
  /// <summary>Radians around the view axis or, for a mesh, its z axis.</summary>
  [Export] public Vector2 Rotation2D;
  /// <summary>A fixed tilt of the particle's mesh, in radians.</summary>
  [Export] public Vector3 MeshTilt;
  [Export] public Color Color = Colors.White;

  [ExportGroup("Emission")]
  [Export] public float RateOverTime;
  /// <summary>Particles per meter that the node moves.</summary>
  [Export] public float RateOverDistance;
  [Export] public float[] BurstTimes = Array.Empty<float>();
  [Export] public int[] BurstCounts = Array.Empty<int>();

  [ExportGroup("Shape")]
  [Export] public EShape Shape;
  [Export] public float ShapeRadius = 1;
  /// <summary>1 emits from the whole volume, 0 from the surface.</summary>
  [Export] public float ShapeThickness = 1;
  /// <summary>Half the opening angle of the cone, in degrees.</summary>
  [Export] public float ShapeAngle = 25;
  [Export] public Vector3 ShapePosition;
  /// <summary>Degrees, in Unity's order.</summary>
  [Export] public Vector3 ShapeRotation;
  [Export] public Vector3 ShapeScale = Vector3.One;

  [ExportGroup("Motion")]
  [Export] public Vector3 VelocityMin;
  [Export] public Vector3 VelocityMax;
  /// <summary>Radians per second around the node's y axis.</summary>
  [Export] public float OrbitalY;
  [Export] public float Radial;
  [Export] public float Drag;
  /// <summary>Radians per second. Only z turns a billboard.</summary>
  [Export] public Vector3 SpinMin;
  [Export] public Vector3 SpinMax;
  [Export] public float NoiseStrength;
  [Export] public float NoiseFrequency = 1;
  [Export] public float NoiseScroll;

  [ExportGroup("Over Lifetime")]
  [Export] public Curve SizeOverLifetime;
  [Export] public Gradient ColorOverLifetime;

  [ExportGroup("Rendering")]
  [Export] public ERender Render;
  [Export] public float LengthScale = 1;
  [Export] public float VelocityScale;
  [Export] public Mesh Mesh;
  /// <summary>The mesh turns with the node. Otherwise it is aligned to the world.</summary>
  [Export] public bool AlignToNode;
  [Export] public Material Material;

  [ExportGroup("Trails")]
  [Export] public Material TrailMaterial;
  /// <summary>How long a trail point lives, as a fraction of the particle's lifetime.</summary>
  [Export] public float TrailLifetime;
  [Export] public float TrailMinDistance = 0.1f;
  [Export] public Curve TrailWidth;
  [Export] public Gradient TrailColor;

  struct Particle {
    public Vector3 Position;       // in the space of the simulation
    public Vector3 Velocity;
    public Vector3 AddedVelocity;  // of the last step, for the stretching
    public Vector3 LinearVelocity;
    public Vector3 Rotation;
    public Vector3 Spin;
    public float Age;
    public float Lifetime;
    public float Size;
    public Trail Trail;
  }

  readonly record struct TrailPoint(Vector3 Position, float Time);

  sealed class Trail {
    public readonly List<TrailPoint> Points = new();
    public Vector3 Head;
    public Color Color;
    public float Lifetime;
    public bool IsAlive = true;
  }

  static readonly Random Random = new();

  Particle[] _particles = Array.Empty<Particle>();
  readonly List<Trail> _trails = new();
  int _count;
  MultiMeshInstance3D _renderer;
  MultiMesh _multiMesh;
  float[] _buffer = Array.Empty<float>();
  MeshInstance3D _trailRenderer;
  ArrayMesh _trailMesh;
  float[] _sizeLut;
  Color[] _colorLut;
  float[] _trailWidthLut;
  Color[] _trailColorLut;

  bool _isPlaying;
  bool _isEmitting;
  bool _isReleased;
  bool _hasPreviousPosition;
  Vector3 _previousPosition;
  Quaternion _rotation = Quaternion.Identity;
  float _time;
  float _emitTime;
  float _emitDistance;
  float _releaseTime;

  /// <summary>Multiplies the alpha of all particles.</summary>
  public float Fade { get; set; } = 1;

  public int ParticleCount => _count;
  public bool IsEmitting => _isEmitting;

  /// <summary>The highest number of particles since the start. For checks.</summary>
  public int PeakCount { get; private set; }

  public override void _Ready() {
    ProcessPriority = 1000;
    _particles = new Particle[Math.Max(1, MaxParticles)];
    _sizeLut = Bake(SizeOverLifetime);
    _colorLut = Bake(ColorOverLifetime, Color);
    if (Render != ERender.None) {
      _multiMesh = new MultiMesh {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
        UseColors = true,
        Mesh = Render == ERender.Mesh ? Mesh : new QuadMesh(),
      };
      _renderer = new MultiMeshInstance3D { Multimesh = _multiMesh, MaterialOverride = Material };
      AddRenderer(_renderer);
    }
    if (TrailMaterial != null) {
      _trailWidthLut = Bake(TrailWidth);
      _trailColorLut = Bake(TrailColor, Colors.White);
      _trailMesh = new ArrayMesh();
      _trailRenderer = new MeshInstance3D { Mesh = _trailMesh, MaterialOverride = TrailMaterial };
      AddRenderer(_trailRenderer);
    }
    if (IsVisibleInTree()) {
      Restart();
    }
  }

  public override void _Notification(int what) {
    if (what != NotificationVisibilityChanged || !IsNodeReady() || _isReleased) {
      return;
    }
    if (!IsInsideTree() || !IsVisibleInTree()) {
      Clear();
      _isPlaying = false;
    } else if (!_isPlaying) {
      Restart();
    }
  }

  public override void _Process(double delta) {
    if (!_isPlaying) {
      return;
    }
    if (_isReleased && (_releaseTime -= (float)delta) <= 0) {
      QueueFree();
      return;
    }
    var remaining = Mathf.Min((float)delta, 0.25f);
    var position = GlobalPosition;
    if (!_hasPreviousPosition) {
      // Not in _Ready(): the view of an entity gets its position after it entered the tree.
      _hasPreviousPosition = true;
      _previousPosition = position;
    }
    UpdateRotation();
    var steps = Math.Max(1, Mathf.CeilToInt(remaining / MaxStep));
    var start = _previousPosition;
    for (var i = 0; i < steps; ++i) {
      var from = start.Lerp(position, (float)i / steps);
      Step(remaining / steps, from, start.Lerp(position, (float)(i + 1) / steps));
    }
    _previousPosition = position;
    Draw();
  }

  /// <summary>Starts from the beginning, without particles.</summary>
  public void Restart() {
    Clear();
    _isPlaying = true;
    _isEmitting = true;
    _hasPreviousPosition = false;
    _time = -StartDelay;
    _emitTime = 0;
    _emitDistance = 0;
    PeakCount = 0;
  }

  /// <summary>Emits no more particles. The living ones go on.</summary>
  public void StopEmitting() => _isEmitting = false;

  /// <summary>
  /// Moves the system to another parent, where it lets its particles die and frees itself after
  /// <paramref name="time"/> seconds: the trail of a projectile that is gone.
  /// </summary>
  public void Release(Node parent, float time) {
    var transform = GlobalTransform;
    _isReleased = true;
    _releaseTime = time;
    StopEmitting();
    Owner = null;
    GetParent().RemoveChild(this);
    parent.AddChild(this);
    GlobalTransform = transform;
  }

  void Clear() {
    _count = 0;
    _trails.Clear();
    Fade = 1;
    if (_multiMesh != null) {
      _multiMesh.VisibleInstanceCount = 0;
      _renderer.Visible = false;
    }
    if (_trailRenderer != null) {
      _trailRenderer.Visible = false;
    }
  }

  void AddRenderer(GeometryInstance3D renderer) {
    renderer.TopLevel = true;   // the particles are drawn in world space
    renderer.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    renderer.SortingUseAabbCenter = false;
    renderer.Visible = false;
    AddChild(renderer, false, InternalMode.Back);
  }

  void UpdateRotation() {
    var basis = GlobalBasis;
    if (Mathf.Abs(basis.Determinant()) > 1e-9f) {   // an animated scale can be 0
      _rotation = basis.GetRotationQuaternion();
    }
  }

  Vector3 ParticleScale => Scaling switch {
    EScaling.Hierarchy => GlobalBasis.Scale,
    EScaling.Local => Scale,
    _ => Vector3.One,
  };

  void Step(float deltaTime, Vector3 from, Vector3 to) {
    Simulate(deltaTime);
    var before = _time;
    _time += deltaTime;
    if (!_isEmitting || _time < 0) {
      return;
    }
    before = Mathf.Max(before, 0);
    var isActive = Looping || before < Duration;
    if (!isActive) {
      return;
    }
    if (RateOverTime > 0) {
      var interval = 1 / RateOverTime;
      _emitTime += (Looping ? _time : Mathf.Min(_time, Duration)) - before;
      while (_emitTime >= interval) {
        _emitTime -= interval;
        var age = Mathf.Min(_emitTime, deltaTime);
        Emit(to.Lerp(from, deltaTime > 0 ? age / deltaTime : 0), age);
      }
    }
    if (RateOverDistance > 0) {
      var distance = from.DistanceTo(to);
      var interval = 1 / RateOverDistance;
      _emitDistance += distance;
      while (_emitDistance >= interval) {
        _emitDistance -= interval;
        var fraction = distance > 0 ? Mathf.Min(1, _emitDistance / distance) : 0;
        Emit(to.Lerp(from, fraction), deltaTime * fraction);
      }
    }
    for (var i = 0; i < BurstTimes.Length; ++i) {
      if (IsBurst(BurstTimes[i], before, _time)) {
        for (var k = 0; k < BurstCounts[i]; ++k) {
          Emit(to, 0);
        }
      }
    }
  }

  bool IsBurst(float time, float before, float now) {
    if (time > Duration) {
      return false;
    }
    if (!Looping) {
      return time >= before && time < now;
    }
    var loop = Mathf.Ceil((before - time) / Duration);
    return time + Mathf.Max(0, loop) * Duration < now;
  }

  void Emit(Vector3 origin, float age) {
    if (_count == _particles.Length) {
      return;
    }
    ShapePoint(out var position, out var direction);
    var shape = Basis.FromEuler(ShapeRotation * (Mathf.Pi / 180), EulerOrder.Yxz);
    position = ShapePosition + shape * (position * ShapeScale);
    direction = shape * direction;
    var velocity = direction * Pick(Speed);
    if (WorldSpace) {
      position = origin + _rotation * (position * (Scaling == EScaling.Shape ? GlobalBasis.Scale : ParticleScale));
      velocity = _rotation * (velocity * ParticleScale);
    } else if (Scaling == EScaling.Shape) {
      position *= GlobalBasis.Scale;
    }
    ref var particle = ref _particles[_count++];
    particle = new Particle {
      Position = position + velocity * age,
      Velocity = velocity,
      LinearVelocity = Pick(VelocityMin, VelocityMax),
      Rotation = MeshTilt + new Vector3(0, 0, Pick(Rotation2D)),
      Spin = Pick(SpinMin, SpinMax),
      Age = age,
      Lifetime = Mathf.Max(1e-4f, Pick(Lifetime)),
      Size = Pick(Size),
    };
    PeakCount = Math.Max(PeakCount, _count);
    if (TrailMaterial != null) {
      particle.Trail = new Trail { Lifetime = particle.Lifetime * TrailLifetime, Head = position };
      particle.Trail.Points.Add(new TrailPoint(position, _time));
      _trails.Add(particle.Trail);
    }
  }

  void ShapePoint(out Vector3 position, out Vector3 direction) {
    var inner = 1 - ShapeThickness;
    switch (Shape) {
      case EShape.Box:
        position = new Vector3(Unit() - 0.5f, Unit() - 0.5f, Unit() - 0.5f);
        direction = Vector3.Back;   // +z
        return;
      case EShape.Circle:
      case EShape.Cone: {
        var angle = Unit() * Mathf.Tau;
        var fraction = Mathf.Sqrt(Mathf.Lerp(inner * inner, 1, Unit()));
        var side = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
        position = side * (fraction * ShapeRadius);
        if (Shape == EShape.Circle) {
          direction = side;
          return;
        }
        // The particles spread the more the further out they start.
        var tilt = Mathf.DegToRad(ShapeAngle) * fraction;
        direction = side * Mathf.Sin(tilt) + Vector3.Back * Mathf.Cos(tilt);
        return;
      }
      default: {
        var z = Unit() * 2 - 1;
        if (Shape == EShape.Hemisphere) {
          z = Mathf.Abs(z);
        }
        var angle = Unit() * Mathf.Tau;
        var ring = Mathf.Sqrt(1 - z * z);
        direction = new Vector3(ring * Mathf.Cos(angle), ring * Mathf.Sin(angle), z);
        position = direction * (Mathf.Pow(Mathf.Lerp(inner * inner * inner, 1, Unit()), 1 / 3f) * ShapeRadius);
        return;
      }
    }
  }

  void Simulate(float deltaTime) {
    var center = WorldSpace ? GlobalPosition : Vector3.Zero;
    var toWorld = WorldSpace ? _rotation : Quaternion.Identity;
    var toLocal = toWorld.Inverse();
    var gravity = Vector3.Down * (9.81f * Gravity);
    if (!WorldSpace) {
      gravity = _rotation.Inverse() * gravity;
    }
    var hasVelocity = VelocityMin != Vector3.Zero || VelocityMax != Vector3.Zero || OrbitalY != 0 || Radial != 0;
    var orbit = new Quaternion(Vector3.Up, OrbitalY * deltaTime);
    var alive = 0;
    for (var i = 0; i < _count; ++i) {
      ref var particle = ref _particles[i];
      particle.Age += deltaTime;
      if (particle.Age >= particle.Lifetime) {
        if (particle.Trail != null) {
          particle.Trail.IsAlive = false;
        }
        continue;
      }
      particle.Velocity += gravity * deltaTime;
      if (Drag > 0) {
        ApplyDrag(ref particle, deltaTime);
      }
      var added = Vector3.Zero;
      if (hasVelocity) {
        var offset = toLocal * (particle.Position - center);
        var velocity = particle.LinearVelocity;
        if (Radial != 0 && offset.LengthSquared() > 1e-8f) {
          velocity += offset.Normalized() * Radial;
        }
        if (OrbitalY != 0 && deltaTime > 0) {
          velocity += (orbit * offset - offset) / deltaTime;
          particle.Velocity = toWorld * (orbit * (toLocal * particle.Velocity));
        }
        added = toWorld * velocity;
      }
      if (NoiseStrength != 0) {
        added += Noise(particle.Position * NoiseFrequency, (_time + StartDelay) * NoiseScroll) * (NoiseStrength / NoiseFrequency);
      }
      particle.AddedVelocity = added;
      particle.Position += (particle.Velocity + added) * deltaTime;
      particle.Rotation += particle.Spin * deltaTime;
      if (particle.Trail != null) {
        UpdateTrail(ref particle);
      }
      if (alive != i) {
        _particles[alive] = particle;
      }
      ++alive;
    }
    Array.Clear(_particles, alive, _count - alive);
    _count = alive;
    for (var i = _trails.Count - 1; i >= 0; --i) {
      var trail = _trails[i];
      var expired = trail.Points.FindIndex(p => _time - p.Time < trail.Lifetime);
      trail.Points.RemoveRange(0, expired < 0 ? trail.Points.Count : expired);
      if (!trail.IsAlive && trail.Points.Count == 0) {
        _trails.RemoveAt(i);
      }
    }
  }

  // Grows with the particle's area and the square of its speed, the only setting the sample uses.
  void ApplyDrag(ref Particle particle, float deltaTime) {
    var speed = particle.Velocity.Length();
    if (speed <= 0) {
      return;
    }
    var radius = CurrentSize(particle) * 0.5f;
    var loss = Drag * Mathf.Pi * radius * radius * speed * speed * deltaTime;
    particle.Velocity *= Mathf.Max(0, speed - loss) / speed;
  }

  void UpdateTrail(ref Particle particle) {
    var trail = particle.Trail;
    trail.Head = particle.Position;
    trail.Color = CurrentColor(particle);
    if (trail.Points.Count == 0 || trail.Points[^1].Position.DistanceSquaredTo(particle.Position) >= TrailMinDistance * TrailMinDistance) {
      trail.Points.Add(new TrailPoint(particle.Position, _time));
    }
  }

  float CurrentSize(in Particle particle) => particle.Size * Sample(_sizeLut, particle.Age / particle.Lifetime);

  Color CurrentColor(in Particle particle) {
    var color = _colorLut[Mathf.Clamp((int)(particle.Age / particle.Lifetime * _colorLut.Length), 0, _colorLut.Length - 1)];
    color.A *= Fade;
    return color;
  }

  void Draw() {
    var camera = GetViewport()?.GetCamera3D();
    var hasTrails = _trailRenderer != null && _trails.Count > 0;
    if (_trailRenderer != null) {
      _trailRenderer.Visible = false;
    }
    if (_renderer != null) {
      _renderer.Visible = _count > 0 && camera != null;
    }
    if (camera == null || (_count == 0 && !hasTrails)) {
      return;
    }
    var origin = GlobalPosition;
    var toWorld = WorldSpace ? Godot.Transform3D.Identity
      : new Godot.Transform3D(new Basis(_rotation).ScaledLocal(ParticleScale), origin);
    if (_count > 0 && _renderer != null) {
      DrawParticles(camera, origin, toWorld);
    }
    if (hasTrails) {
      DrawTrails(camera, origin, toWorld);
    }
  }

  void DrawParticles(Camera3D camera, Vector3 origin, in Godot.Transform3D toWorld) {
    const int Stride = 16;
    if (_buffer.Length < _count * Stride) {
      var capacity = Math.Max(16, (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)_count));
      _multiMesh.InstanceCount = capacity;
      _buffer = new float[capacity * Stride];
    }
    var cameraTransform = camera.GlobalTransform;
    // The world is the mirror image of Unity's, so is a billboard.
    var right = -cameraTransform.Basis.X.Normalized();
    var up = cameraTransform.Basis.Y.Normalized();
    var viewport = camera.GetViewport().GetVisibleRect().Size;
    // Unity's default limit: half of the viewport.
    var maxSizePerMeter = Mathf.Tan(Mathf.DegToRad(camera.Fov) * 0.5f) * Mathf.Max(1, viewport.X / Mathf.Max(1, viewport.Y));
    var scale = Mathf.Abs(ParticleScale.X);
    var bounds = new Aabb(toWorld * _particles[0].Position - origin, Vector3.Zero);
    var maxSize = 0f;
    for (var i = 0; i < _count; ++i) {
      ref var particle = ref _particles[i];
      var position = toWorld * particle.Position;
      var size = CurrentSize(particle) * scale;
      if (Render != ERender.Mesh) {
        size = Mathf.Min(size, Mathf.Max(0, (cameraTransform.Origin - position).Dot(cameraTransform.Basis.Z)) * maxSizePerMeter);
      }
      Basis basis;
      switch (Render) {
        case ERender.Mesh:
          basis = Basis.FromEuler(particle.Rotation, EulerOrder.Yxz).Scaled(Vector3.One * size);
          if (AlignToNode) {
            basis = new Basis(_rotation) * basis;
          }
          break;
        case ERender.Stretched: {
          var velocity = particle.Velocity + particle.AddedVelocity;
          if (!WorldSpace) {
            velocity = toWorld.Basis * velocity;
          }
          var speed = velocity.Length();
          var view = cameraTransform.Origin - position;
          var direction = speed > 1e-4f ? velocity / speed : up;
          var side = direction.Cross(view);
          side = side.LengthSquared() > 1e-8f ? side.Normalized() : right;
          var length = size * LengthScale + speed * VelocityScale;
          // The left of the texture is the head, at the particle's position.
          basis = new Basis(-direction * length, side * size, direction.Cross(side) * size);
          position -= direction * (length * 0.5f);
          maxSize = Mathf.Max(maxSize, length);
          break;
        }
        case ERender.Horizontal: {
          var (sin, cos) = Mathf.SinCos(particle.Rotation.Z);
          basis = new Basis(new Vector3(cos, 0, sin) * size, new Vector3(-sin, 0, cos) * size, Vector3.Up * size);
          break;
        }
        default: {
          var (sin, cos) = Mathf.SinCos(particle.Rotation.Z);
          var x = right * cos - up * sin;
          var y = right * sin + up * cos;
          basis = new Basis(x * size, y * (size * StretchY), x.Cross(y) * size);
          maxSize = Mathf.Max(maxSize, size * StretchY);
          break;
        }
      }
      position -= origin;
      bounds = bounds.Expand(position);
      maxSize = Mathf.Max(maxSize, size);
      var color = CurrentColor(particle);
      var at = i * Stride;   // the oldest first, so the youngest is in front
      _buffer[at] = basis.X.X;
      _buffer[at + 1] = basis.Y.X;
      _buffer[at + 2] = basis.Z.X;
      _buffer[at + 3] = position.X;
      _buffer[at + 4] = basis.X.Y;
      _buffer[at + 5] = basis.Y.Y;
      _buffer[at + 6] = basis.Z.Y;
      _buffer[at + 7] = position.Y;
      _buffer[at + 8] = basis.X.Z;
      _buffer[at + 9] = basis.Y.Z;
      _buffer[at + 10] = basis.Z.Z;
      _buffer[at + 11] = position.Z;
      _buffer[at + 12] = color.R;
      _buffer[at + 13] = color.G;
      _buffer[at + 14] = color.B;
      _buffer[at + 15] = color.A;
    }
    RenderingServer.MultimeshSetBuffer(_multiMesh.GetRid(), _buffer);
    _multiMesh.VisibleInstanceCount = _count;
    _renderer.GlobalTransform = new Godot.Transform3D(Basis.Identity, origin);
    _renderer.CustomAabb = bounds.Grow(maxSize * 2 + 0.01f);
  }

  void DrawTrails(Camera3D camera, Vector3 origin, in Godot.Transform3D toWorld) {
    var vertices = new List<Vector3>();
    var uvs = new List<Vector2>();
    var colors = new List<Color>();
    var indices = new List<int>();
    var eye = camera.GlobalPosition;
    foreach (var trail in _trails) {
      // From the head to the tail. A dead particle's trail ends at its last point.
      var count = trail.Points.Count + 1;
      if (count < 2 || trail.Points[0].Position.DistanceSquaredTo(trail.Head) < 1e-8f) {
        continue;
      }
      var first = vertices.Count;
      for (var i = 0; i < count; ++i) {
        var position = PointOf(trail, i, toWorld);
        var along = (PointOf(trail, Math.Max(i - 1, 0), toWorld) - PointOf(trail, Math.Min(i + 1, count - 1), toWorld)).Normalized();
        var side = along.Cross(eye - position);
        side = side.LengthSquared() > 1e-10f ? side.Normalized() : Vector3.Zero;
        var fraction = (float)i / (count - 1);
        side *= Sample(_trailWidthLut, fraction) * 0.5f;
        var color = trail.Color * _trailColorLut[(int)(fraction * (_trailColorLut.Length - 1))];
        vertices.Add(position - origin + side);
        vertices.Add(position - origin - side);
        uvs.Add(new Vector2(fraction, 0));
        uvs.Add(new Vector2(fraction, 1));
        colors.Add(color);
        colors.Add(color);
        if (i > 0) {
          var at = first + i * 2;
          indices.AddRange([at - 2, at - 1, at, at, at - 1, at + 1]);
        }
      }
    }
    if (indices.Count == 0) {
      return;
    }
    var arrays = new Godot.Collections.Array();
    arrays.Resize((int)Godot.Mesh.ArrayType.Max);
    arrays[(int)Godot.Mesh.ArrayType.Vertex] = vertices.ToArray();
    arrays[(int)Godot.Mesh.ArrayType.TexUV] = uvs.ToArray();
    arrays[(int)Godot.Mesh.ArrayType.Color] = colors.ToArray();
    arrays[(int)Godot.Mesh.ArrayType.Index] = indices.ToArray();
    _trailMesh.ClearSurfaces();
    _trailMesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
    _trailRenderer.GlobalTransform = new Godot.Transform3D(Basis.Identity, origin);
    _trailRenderer.Visible = true;
  }

  static Vector3 PointOf(Trail trail, int index, in Godot.Transform3D toWorld) =>
    toWorld * (index == 0 ? trail.Head : trail.Points[^index].Position);

  static float[] Bake(Curve curve) {
    if (curve == null) {
      return null;
    }
    var lut = new float[LutSize + 1];
    for (var i = 0; i < lut.Length; ++i) {
      lut[i] = curve.Sample((float)i / LutSize);
    }
    return lut;
  }

  // Unity interpolates and multiplies the sRGB values and converts the result.
  static Color[] Bake(Gradient gradient, Color tint) {
    var lut = new Color[gradient == null ? 1 : LutSize];
    for (var i = 0; i < lut.Length; ++i) {
      lut[i] = (gradient == null ? tint : gradient.Sample((i + 0.5f) / LutSize) * tint).SrgbToLinear();
    }
    return lut;
  }

  static float Sample(float[] lut, float time) {
    if (lut == null) {
      return 1;
    }
    var x = Mathf.Clamp(time, 0, 1) * LutSize;
    var i = Math.Min((int)x, LutSize - 1);
    return Mathf.Lerp(lut[i], lut[i + 1], x - i);
  }

  static float Unit() => Random.NextSingle();
  static float Pick(Vector2 range) => Mathf.Lerp(range.X, range.Y, Unit());
  static Vector3 Pick(Vector3 min, Vector3 max) => new(Mathf.Lerp(min.X, max.X, Unit()), Mathf.Lerp(min.Y, max.Y, Unit()), Mathf.Lerp(min.Z, max.Z, Unit()));

  /// <summary>A smooth vector field with values of about -1 to 1.</summary>
  static Vector3 Noise(Vector3 at, float scroll) =>
    new(Value(at.Y + 31.4f, at.Z, scroll), Value(at.Z + 57.1f, at.X, scroll), Value(at.X + 83.7f, at.Y, scroll));

  static float Value(float x, float y, float z) {
    var (fx, fy, fz) = (Mathf.Floor(x), Mathf.Floor(y), Mathf.Floor(z));
    var (ix, iy, iz) = ((int)fx, (int)fy, (int)fz);
    var (tx, ty, tz) = (Smooth(x - fx), Smooth(y - fy), Smooth(z - fz));
    float Row(int dy, int dz) => Mathf.Lerp(Hash(ix, iy + dy, iz + dz), Hash(ix + 1, iy + dy, iz + dz), tx);
    return Mathf.Lerp(Mathf.Lerp(Row(0, 0), Row(1, 0), ty), Mathf.Lerp(Row(0, 1), Row(1, 1), ty), tz);
  }

  static float Smooth(float t) => t * t * (3 - 2 * t);

  static float Hash(int x, int y, int z) {
    var h = unchecked((uint)(x * 374761393 + y * 668265263 + z * 1274126177));
    h = unchecked((h ^ (h >> 13)) * 1274126177);
    return ((h ^ (h >> 16)) & 0xFFFF) / 32767.5f - 1;
  }
}
