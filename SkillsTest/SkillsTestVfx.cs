namespace SkillsTest {
  using Godot;
  using Quantum.Addons.Skills;

  /// <summary>
  /// The placeholder animation of a view object, a child of its root (<see cref="SkillViewObjectNode"/> or
  /// <see cref="AuraViewObjectNode"/>): the mesh grows in on the spawn and shrinks during the despawn delay, red when the
  /// spawn was mispredicted. With a <see cref="Lifetime"/> the object frees itself, as one without AutoDespawn must.
  /// Main thread.
  /// </summary>
  public partial class SkillsTestVfx : Node {
    /// <summary>The mesh that shows the object, with a material of its own scene.</summary>
    [Export] public MeshInstance3D Mesh;

    /// <summary>Seconds until the object frees itself; 0: the view despawns it.</summary>
    [Export] public float Lifetime;

    /// <summary>The scale the mesh reaches.</summary>
    [Export] public float Size = 1;

    /// <summary>Seconds the mesh takes to reach its scale.</summary>
    [Export] public float GrowTime = 0.15f;

    Tween _tween;

    public override void _Ready() {
      switch (GetParent()) {
        case SkillViewObjectNode skill:
          skill.Initialized += OnInitialized;
          skill.Deinitialized += OnDeinitialized;
          break;
        case AuraViewObjectNode aura:
          aura.Initialized += OnInitialized;
          aura.Deinitialized += OnDeinitialized;
          break;
      }
    }

    void OnInitialized() {
      Mesh.MaterialOverride = null;
      Mesh.Scale = Vector3.One * 0.01f;
      Animate(Size, GrowTime);
      if (Lifetime > 0) {
        _tween.TweenInterval(Mathf.Max(0, Lifetime - GrowTime));
        _tween.TweenCallback(Callable.From(GetParent().QueueFree));
      }
    }

    void OnDeinitialized(EDespawnReason reason, float delay) {
      if (reason == EDespawnReason.Mispredicted) {
        Mesh.MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Red, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
      }
      if (delay > 0) {
        Animate(0.01f, delay);
      }
    }

    void Animate(float size, float time) {
      _tween?.Kill();
      _tween = CreateTween();
      _tween.TweenProperty(Mesh, "scale", Vector3.One * size, time);
    }
  }
}
