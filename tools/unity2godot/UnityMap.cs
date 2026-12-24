namespace Unity2Godot;

using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>
/// The colliders of the map asset Unity baked for the scene. The level is baked again in Godot; this is only the source
/// of what the scene's YAML does not contain, because it is in the FBX files: collision meshes and their child nodes.
/// </summary>
sealed class UnityMap {
  public sealed record Collider(string Name, string ShapeType, Pose Pose, Vector3 BoxExtents, Vector3[] Triangles);

  public readonly List<Collider> Colliders = new();
  public readonly string MapGuid;
  public readonly string MeshDataGuid;

  public UnityMap(UnityProject project, string path) {
    var body = project.Documents(path).Single().Body;
    MapGuid = body.Map("Identifier").Map("Guid").Text("Value");
    MeshDataGuid = body.Map("StaticColliders3DTrianglesData").Map("Id").Text("Value");
    var mesh = project.Documents(Path.ChangeExtension(path, null) + "_mesh.asset").Single().Body;
    if (mesh.Map("Identifier").Map("Guid").Text("Value") != MeshDataGuid || mesh.Text("IsCompressed") != "0") {
      throw new InvalidDataException($"{path}: unexpected mesh data");
    }
    var meshes = Meshes(Convert.FromHexString(mesh.Text("Data")));
    var index = 0;
    foreach (YamlMap collider in body.List("StaticColliders3D")) {
      var rotation = collider.Map("Rotation");
      Colliders.Add(new Collider(collider.Map("StaticData").Text("Name"), collider.Text("ShapeType"),
        new Pose(Vector(collider.Map("Position")), Quaternion.Normalize(new Quaternion(Fp(rotation, "X"), Fp(rotation, "Y"), Fp(rotation, "Z"), Fp(rotation, "W"))), Vector3.One),
        Vector(collider.Map("BoxExtents")), meshes.GetValueOrDefault(index++)));
    }
  }

  /// <summary>
  /// The corners of each mesh collider's triangles in the world, by collider index. The data is what
  /// <c>Map.SerializeStaticColliderTriangles</c> writes, all <c>int</c>: the number of all triangles and of colliders,
  /// then per collider its index, its numbers of vertices and triangles, the vertices (raw FP) and the triangles.
  /// </summary>
  static Dictionary<int, Vector3[]> Meshes(byte[] data) {
    var values = MemoryMarshal.Cast<byte, int>(data);
    var meshes = new Dictionary<int, Vector3[]>();
    var at = 2;
    for (var i = 0; i < values[1]; ++i) {
      var (index, vertexCount, triangleCount) = (values[at], values[at + 1], values[at + 2]);
      var vertices = values.Slice(at + 3, vertexCount * 3);
      var triangles = values.Slice(at + 3 + vertexCount * 3, triangleCount * 3);
      at += 3 + (vertexCount + triangleCount) * 3;
      var corners = new Vector3[triangles.Length];
      for (var c = 0; c < corners.Length; ++c) {
        var v = triangles[c] * 3;
        corners[c] = new Vector3(vertices[v], vertices[v + 1], vertices[v + 2]) / 65536f;
      }
      meshes.Add(index, corners);
    }
    return at == values.Length && meshes.Values.Sum(m => m.Length) == values[0] * 3 ? meshes : throw new InvalidDataException("unexpected mesh data");
  }

  public static Vector3 Vector(YamlMap map) => new(Fp(map, "X"), Fp(map, "Y"), Fp(map, "Z"));
  public static float Fp(YamlMap map, string key) => long.Parse(map.Map(key).Text("RawValue"), CultureInfo.InvariantCulture) / 65536f;
}
