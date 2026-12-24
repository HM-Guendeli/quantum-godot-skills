namespace SkillsArena;

using Godot;

/// <summary>What the scripts of an effect do with its particle systems.</summary>
public interface IVfxParticles {
  /// <summary>Multiplies the alpha of all particles.</summary>
  float Fade { get; set; }

  /// <summary>Emits no more particles. The living ones go on.</summary>
  void StopEmitting();

  /// <summary>
  /// Moves the system to another parent, where it lets its particles die and frees itself after
  /// <paramref name="time"/> seconds: the trail of a projectile that is gone.
  /// </summary>
  void Release(Node parent, float time);
}
