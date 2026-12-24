namespace Starter {
  using Godot;

  /// <summary>
  /// Shows a mesh static collider: builds this node's mesh from the faces of the <see cref="Shape"/>'s
  /// <see cref="ConcavePolygonShape3D"/> when the game runs (the editor shows the shape itself). The level's mesh statics
  /// are the triangles of the Unity sample's map, so the level needs no model of its own to show them. Main thread.
  /// </summary>
  public partial class StaticMeshView : MeshInstance3D {
    /// <summary>The collision shape whose trimesh this node shows; a sibling, so both share the body's transform.</summary>
    [Export] public CollisionShape3D Shape;

    public override void _Ready() {
      if (Shape?.Shape is not ConcavePolygonShape3D trimesh) {
        return;
      }
      var surface = new SurfaceTool();
      surface.Begin(Mesh.PrimitiveType.Triangles);
      foreach (var vertex in trimesh.Data) {
        surface.AddVertex(vertex);
      }
      surface.GenerateNormals();
      Mesh = surface.Commit();
    }
  }
}
