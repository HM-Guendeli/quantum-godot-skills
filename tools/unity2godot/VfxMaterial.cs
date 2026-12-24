namespace Unity2Godot;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>A material of one of the sample's <c>Arena/VFX</c> shaders as a <c>ShaderMaterial</c> of its port in <c>Arena/Shaders/VFX</c>.</summary>
static class VfxMaterial {
  // Handled by the shader's variant and by "additive", or without effect in the sample's materials.
  static readonly HashSet<string> Ignored = new(StringComparer.Ordinal) { "_Cull", "_SrcBlend", "_DstBlend", "_ZWrite", "_CameraFade", "_CameraFadeFar", "_CameraFadeNear" };

  /// <summary>"_BaseColor" as "base_color".</summary>
  public static string UniformName(string property) =>
    property == "_SoftFade" ? "soft_fade_on" : Regex.Replace(property.TrimStart('_'), "(?<=[a-z0-9])([A-Z])", "_$1").ToLowerInvariant();

  /// <summary>The material's text. <paramref name="addTexture"/> gets the Unity path of each texture it uses.</summary>
  public static string Convert(UnityProject project, string projectFolder, string path, string shader, Action<string> addTexture) {
    var body = project.Documents(path).Single(d => d.TypeName == "Material").Body;
    var saved = body.Map("m_SavedProperties");
    var floats = Entries(saved, "m_Floats").ToDictionary(e => e.Name, e => float.Parse((string)e.Value, CultureInfo.InvariantCulture));
    var isSolid = floats.GetValueOrDefault("_ZWrite") == 1;
    var target = project.GodotPath(shader);
    if (isSolid) {
      if (!shader.EndsWith("/Emissive.shader", StringComparison.Ordinal) || floats["_Alpha"] != 1) {
        throw new InvalidDataException("only an opaque Emissive material may write depth");
      }
      target = target.Replace("Emissive.gdshader", "EmissiveSolid.gdshader");
    }
    var uniforms = Uniforms(Path.Combine(projectFolder, target["res://".Length..]));
    var external = new StringBuilder($"[ext_resource type=\"Shader\" path=\"{target}\" id=\"1_shader\"]\n");
    var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal);
    void Set(string property, Func<string, string> value) {
      if (Ignored.Contains(property)) {
        return;
      }
      var name = UniformName(property);
      if (!uniforms.TryGetValue(name, out var type)) {
        throw new InvalidDataException($"{target} has no uniform for {property}");
      }
      parameters[name] = value(type);
    }

    foreach (var (name, value) in floats) {
      Set(name, type => type == "bool" ? value != 0 ? "true" : "false" : UnityCurve.Float(value));
    }
    foreach (var (name, value) in Entries(saved, "m_Colors")) {
      var map = (YamlMap)value;
      var numbers = string.Join(", ", new[] { "r", "g", "b", "a" }.Select(c => SceneText.Number((float)UnityCurve.Number(map, c))));
      Set(name, type => type == "color" ? $"Color({numbers})" : $"Vector4({numbers})");
    }
    var textures = 1;
    foreach (var (name, value) in Entries(saved, "m_TexEnvs")) {
      var map = (YamlMap)value;
      var reference = map.Map("m_Texture");
      if (UnityProject.IsNull(reference)) {
        continue;
      }
      var texture = project.PathOf(reference);
      addTexture(texture);
      external.Append($"[ext_resource type=\"Texture2D\" path=\"{project.GodotPath(texture)}\" id=\"{++textures}_{Path.GetFileNameWithoutExtension(texture)}\"]\n");
      Set(name, _ => $"ExtResource(\"{textures}_{Path.GetFileNameWithoutExtension(texture)}\")");
      var tiling = $"{map.Map("m_Scale").Text("x")}, {map.Map("m_Scale").Text("y")}, {map.Map("m_Offset").Text("x")}, {map.Map("m_Offset").Text("y")}";
      if (tiling != "1, 1, 0, 0") {
        Set(name + "ST", _ => $"Vector4({tiling})");
      }
    }
    // Unity does not store a property that the shader got later. A clip can only animate a value that is there.
    foreach (var (name, value) in Defaults(Path.Combine(projectFolder, target["res://".Length..]))) {
      parameters.TryAdd(name, value);
    }
    if (uniforms.ContainsKey("additive")) {
      parameters["additive"] = floats.GetValueOrDefault("_DstBlend", 10) == 1 ? "true" : "false";
    }
    var queue = int.Parse(body.Text("m_CustomRenderQueue"), CultureInfo.InvariantCulture);
    var priority = isSolid || queue < 0 ? 0 : queue - 3000;
    return $"[gd_resource type=\"ShaderMaterial\" format=3]\n\n{external}\n[resource]\n{(priority != 0 ? $"render_priority = {priority}\n" : "")}shader = ExtResource(\"1_shader\")\n"
      + string.Concat(parameters.Select(p => $"shader_parameter/{p.Key} = {p.Value}\n"));
  }

  static IEnumerable<(string Name, object Value)> Entries(YamlMap saved, string list) =>
    (saved.List(list) ?? []).Cast<YamlMap>().SelectMany(e => e.Keys.Select(k => (k, e[k])));

  static IEnumerable<(string Name, string Value)> Defaults(string shader) =>
    Regex.Matches(File.ReadAllText(shader), @"^uniform float (\w+)[^=;]*= ([\d.-]+);", RegexOptions.Multiline).Select(m => (m.Groups[1].Value, m.Groups[2].Value));

  // "color" for a vec4 that Godot converts from sRGB.
  static Dictionary<string, string> Uniforms(string shader) {
    var text = File.ReadAllText(shader);
    var uniforms = Regex.Matches(text, @"^uniform (\w+) (\w+)([^=;]*)", RegexOptions.Multiline)
      .ToDictionary(m => m.Groups[2].Value, m => m.Groups[3].Value.Contains("source_color") && m.Groups[1].Value == "vec4" ? "color" : m.Groups[1].Value);
    foreach (Match include in Regex.Matches(text, "^#include \"(.*)\"", RegexOptions.Multiline)) {
      foreach (var (name, type) in Uniforms(Path.Combine(Path.GetDirectoryName(shader)!, include.Groups[1].Value))) {
        uniforms[name] = type;
      }
    }
    return uniforms;
  }
}
