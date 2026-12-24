namespace Unity2Godot;

using System.Globalization;
using System.Text;

/// <summary>
/// A mesh asset as an OBJ file. The numbers stay Unity's. Unity's triangles, clockwise in its left-handed space, are
/// counterclockwise in a right-handed one, which is what an OBJ has. Godot's importer flips v.
/// </summary>
static class VfxMesh {
  public static string Convert(YamlMap mesh) {
    var data = mesh.Map("m_VertexData");
    var count = int.Parse(data.Text("m_VertexCount"), CultureInfo.InvariantCulture);
    var channels = data.List("m_Channels").Cast<YamlMap>().ToList();
    var bytes = System.Convert.FromHexString(data.Text("_typelessdata"));
    if (mesh.Text("m_IndexFormat") != "0" || mesh.List("m_SubMeshes").Count != 1 || ((YamlMap)mesh.List("m_SubMeshes")[0]).Text("topology") != "0"
        || channels.Any(c => c.Text("stream") != "0" || c.Text("format") != "0") || bytes.Length % count != 0) {
      throw new InvalidDataException("only a mesh with one part, 16 bit indices and one stream of floats is converted");
    }
    var stride = bytes.Length / count;
    var text = new StringBuilder($"# {mesh.Text("m_Name")}, converted by tools/unity2godot\no {mesh.Text("m_Name")}\n");
    foreach (var (prefix, channel, size) in new[] { ("v", 0, 3), ("vt", 4, 2), ("vn", 1, 3) }) {
      if (channels[channel].Text("dimension") != size.ToString(CultureInfo.InvariantCulture)) {
        throw new InvalidDataException($"channel {channel} has {channels[channel].Text("dimension")} components");
      }
      var offset = int.Parse(channels[channel].Text("offset"), CultureInfo.InvariantCulture);
      for (var i = 0; i < count; ++i) {
        text.Append(prefix);
        for (var k = 0; k < size; ++k) {
          text.Append(' ').Append(SceneText.Number(BitConverter.ToSingle(bytes, i * stride + offset + k * 4)));
        }
        text.Append('\n');
      }
    }
    var indices = System.Convert.FromHexString(mesh.Text("m_IndexBuffer"));
    for (var i = 0; i < indices.Length; i += 6) {
      text.Append('f');
      for (var k = 0; k < 6; k += 2) {
        var index = BitConverter.ToUInt16(indices, i + k) + 1;
        text.Append($" {index}/{index}/{index}");
      }
      text.Append('\n');
    }
    return text.ToString();
  }

  public static string ImportSettings(string path) =>
    $"[remap]\n\nimporter=\"wavefront_obj\"\nimporter_version=1\ntype=\"Mesh\"\n\n[deps]\n\nsource_file=\"{path}\"\n\n[params]\n\n"
    + "generate_tangents=false\ngenerate_lods=false\ngenerate_shadow_mesh=false\ngenerate_lightmap_uv2=false\nforce_disable_mesh_compression=true\n";
}
