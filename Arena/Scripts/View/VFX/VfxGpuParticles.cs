namespace SkillsArena;

using System;
using Godot;

/// <summary>
/// A particle system of the sample on the GPU, with <c>ParticleProcess.gdshader</c> as its process material. The script
/// only starts it anew when it becomes visible, as an activated Unity object, and stops it. A child of this type is the
/// trail of these particles: it gets the same seed, so it computes the same movement. Main thread.
/// </summary>
[GlobalClass]
public partial class VfxGpuParticles : GpuParticles3D, IVfxParticles {
  // The shader emits only at 1, and multiplies the alpha by it.
  const float Stopped = 0.9999f;

  float _releaseTime = -1;
  bool _isStarted;

  public float Fade {
    get => AmountRatio;
    set => AmountRatio = value;
  }

  bool IsTrail => GetParent() is VfxGpuParticles;

  public override void _Ready() {
    // Not started here: the view of an entity gets its position after it entered the tree.
    Emitting = false;
  }

  public override void _Notification(int what) {
    if (what == NotificationVisibilityChanged && IsNodeReady() && _releaseTime < 0 && !IsVisibleInTree()) {
      _isStarted = false;
      Emitting = false;
    }
  }

  public override void _Process(double delta) {
    if (_releaseTime >= 0) {
      _releaseTime -= (float)delta;
      if (_releaseTime < 0) {
        QueueFree();
      }
    } else if (!_isStarted && !IsTrail && IsVisibleInTree()) {
      Start((uint)Random.Shared.Next());
    }
  }

  void Start(uint seed) {
    _isStarted = true;
    UseFixedSeed = true;
    Seed = seed;
    AmountRatio = 1;
    Restart(true);
    Emitting = true;
    foreach (var child in GetChildren()) {
      (child as VfxGpuParticles)?.Start(seed);
    }
  }

  public void StopEmitting() {
    AmountRatio = Stopped;
    if (!OneShot) {
      Emitting = false;
    }
  }

  public void Release(Node parent, float time) {
    if (IsTrail) {
      StopEmitting();
      return;   // goes with its parent
    }
    var transform = GlobalTransform;
    _releaseTime = time;
    StopEmitting();
    Owner = null;
    GetParent().RemoveChild(this);
    parent.AddChild(this);
    GlobalTransform = transform;
  }
}
