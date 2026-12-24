namespace SkillsArena;

using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// A material drawn over meshes in addition to their own. A mesh has one overlay material, so several overlays, the hit
/// flash on an iron skin, are chained through <see cref="Material.NextPass"/>; each mesh has its own chain. Main thread.
/// </summary>
public sealed class VfxOverlay {
  static readonly StringName Strength = "strength";

  readonly List<(MeshInstance3D Mesh, ShaderMaterial Material)> _passes = new();

  public VfxOverlay(ShaderMaterial material, IEnumerable<MeshInstance3D> meshes) {
    foreach (var mesh in meshes.ToList()) {
      var pass = (ShaderMaterial)material.Duplicate();
      pass.NextPass = mesh.MaterialOverlay;
      mesh.MaterialOverlay = pass;
      _passes.Add((mesh, pass));
    }
  }

  public void SetStrength(float strength) {
    foreach (var (_, material) in _passes) {
      material.SetShaderParameter(Strength, strength);
    }
  }

  /// <summary>Takes the material off the meshes that still exist.</summary>
  public void Detach() {
    foreach (var (mesh, material) in _passes) {
      if (!GodotObject.IsInstanceValid(mesh)) {
        continue;
      }
      if (mesh.MaterialOverlay == material) {
        mesh.MaterialOverlay = material.NextPass;
        continue;
      }
      for (var other = mesh.MaterialOverlay; other != null; other = other.NextPass) {
        if (other.NextPass == material) {
          other.NextPass = material.NextPass;
          break;
        }
      }
    }
    _passes.Clear();
  }
}
