namespace Unity2Godot;

using System.Globalization;
using System.Text;

/// <summary>
/// Unity's animation curves, gradients and clips. A curve is a cubic Hermite spline, which Godot's <c>Curve</c> and
/// bezier tracks draw exactly: their handles are a third of the way to the next key.
/// </summary>
static class UnityCurve {
  public readonly record struct Key(double Time, double Value, double In, double Out);

  public static double Number(YamlMap map, string key) => Parse(map.Text(key) ?? throw new InvalidDataException($"no number '{key}'"));

  static double Parse(string text) => text switch {
    "Infinity" or "inf" => double.PositiveInfinity,
    "-Infinity" or "-inf" => double.NegativeInfinity,
    _ => double.Parse(text, CultureInfo.InvariantCulture),
  };

  public static string Text(double value) => SceneText.Number((float)value);

  /// <summary>A number that Godot reads as a float where it knows no type: "1.0", not "1".</summary>
  public static string Float(double value) => Text(value) is var text && text.Contains('.') ? text : text + ".0";

  /// <summary>The keys of a curve. <paramref name="component"/> picks a component of a vector curve.</summary>
  public static List<Key> Keys(YamlMap curve, string component = null) {
    var keys = new List<Key>();
    foreach (YamlMap key in curve.List("m_Curve")) {
      if (key.Text("weightedMode") != "0") {
        throw new InvalidDataException("weighted curve keys are not converted");
      }
      double Value(string name) => component == null ? Number(key, name) : Number(key.Map(name), component);
      keys.Add(new Key(Number(key, "time"), Value("value"), Value("inSlope"), Value("outSlope")));
    }
    return keys;
  }

  /// <summary>The properties of a Godot <c>Curve</c> from 0 to 1.</summary>
  public static string Curve(List<Key> keys, double scale) {
    var points = new StringBuilder();
    foreach (var key in keys) {
      if (!double.IsFinite(key.In) || !double.IsFinite(key.Out)) {
        throw new InvalidDataException("a stepped curve over the lifetime is not converted");
      }
      points.Append(points.Length > 0 ? ", " : "").Append($"Vector2({Text(key.Time)}, {Text(key.Value * scale)}), {Float(key.In * scale)}, {Float(key.Out * scale)}, 0, 0");
    }
    var max = Math.Max(1, Math.Ceiling(keys.Max(k => k.Value * scale) * 1.25));
    var min = Math.Min(0, Math.Floor(keys.Min(k => k.Value * scale)));
    return $"_limits = [{Float(min)}, {Float(max)}, 0.0, 1.0]\n_data = [{points}]\npoint_count = {keys.Count}\n";
  }

  /// <summary>The properties of a Godot <c>Gradient</c>, or null for a white one. Unity's colors and alphas have separate keys.</summary>
  public static string Gradient(YamlMap gradient) {
    if (gradient.Text("m_Mode") != "0") {
      throw new InvalidDataException("only blended gradients are converted");
    }
    var colors = Enumerable.Range(0, int.Parse(gradient.Text("m_NumColorKeys"))).Select(i => (Time: Number(gradient, $"ctime{i}") / 65535, Key: gradient.Map($"key{i}"))).ToList();
    var alphas = Enumerable.Range(0, int.Parse(gradient.Text("m_NumAlphaKeys"))).Select(i => (Time: Number(gradient, $"atime{i}") / 65535, Key: gradient.Map($"key{i}"))).ToList();
    static double At(List<(double Time, YamlMap Key)> keys, string component, double time) {
      var next = keys.FindIndex(k => k.Time >= time);
      if (next <= 0) {
        return Number(keys[next < 0 ? ^1 : 0].Key, component);
      }
      var (a, b) = (keys[next - 1], keys[next]);
      return Number(a.Key, component) + (Number(b.Key, component) - Number(a.Key, component)) * ((time - a.Time) / (b.Time - a.Time));
    }
    var times = colors.Concat(alphas).Select(k => k.Time).Distinct().Order().ToList();
    var points = times.Select(t => new[] { At(colors, "r", t), At(colors, "g", t), At(colors, "b", t), At(alphas, "a", t) }).ToList();
    return points.All(p => p.All(v => v == 1)) ? null
      : $"offsets = PackedFloat32Array({string.Join(", ", times.Select(Text))})\ncolors = PackedColorArray({string.Join(", ", points.SelectMany(p => p).Select(Text))})\n";
  }

  /// <summary>A legacy clip as a Godot <c>Animation</c>. <paramref name="loops"/> comes from the component that plays it.</summary>
  public static string Clip(YamlMap clip, bool loops) {
    foreach (var unsupported in new[] { "m_RotationCurves", "m_CompressedRotationCurves", "m_EulerCurves", "m_PPtrCurves", "m_Events" }) {
      if (clip.List(unsupported) is { Count: > 0 }) {
        throw new InvalidDataException($"{unsupported} are not converted");
      }
    }
    var tracks = new StringBuilder();
    var count = 0;
    void Track(string type, string path, string keys) {
      var prefix = $"tracks/{count++}/";
      tracks.Append($"{prefix}type = \"{type}\"\n{prefix}imported = false\n{prefix}enabled = true\n{prefix}path = NodePath(\"{path}\")\n{prefix}interp = 1\n{prefix}loop_wrap = true\n{prefix}keys = {{\n{keys}\n}}\n");
    }
    static string NodePathOf(YamlMap curve) => curve.Text("path") is { Length: > 0 } path ? path : ".";

    foreach (var (list, property) in new[] { ("m_PositionCurves", "position"), ("m_ScaleCurves", "scale") }) {
      foreach (YamlMap curve in clip.List(list)) {
        foreach (var axis in new[] { "x", "y", "z" }) {
          var keys = Keys(curve.Map("curve"), axis);
          if (property == "scale") {
            // A scale of 0 has no inverse, which Godot needs for the normals.
            keys = keys.Select(k => k.Value == 0 ? k with { Value = 0.0001 } : k).ToList();
          }
          Track("bezier", $"{NodePathOf(curve)}:{property}:{axis}", Bezier(keys));
        }
      }
    }
    foreach (YamlMap curve in clip.List("m_FloatCurves")) {
      var keys = Keys(curve.Map("curve"));
      var attribute = curve.Text("attribute");
      switch (curve.Text("classID")) {
        case "1" when attribute == "m_IsActive":
          keys = keys.Where((k, i) => i == 0 || k.Value != keys[i - 1].Value).ToList();
          Track("value", $"{NodePathOf(curve)}:visible", $"\"times\": PackedFloat32Array({string.Join(", ", keys.Select(k => Text(k.Time)))}),\n"
            + $"\"transitions\": PackedFloat32Array({string.Join(", ", keys.Select(_ => "1"))}),\n\"update\": 1,\n\"values\": [{string.Join(", ", keys.Select(k => k.Value > 0.5 ? "true" : "false"))}]");
          break;
        case "23" when attribute.StartsWith("material._", StringComparison.Ordinal):
          var parts = attribute.Split('.');
          var component = parts.Length < 3 ? "" : ":" + parts[2] switch { "r" => "x", "g" => "y", "b" => "z", "a" => "w", var same => same };
          Track("bezier", $"{NodePathOf(curve)}:material_override:shader_parameter/{VfxMaterial.UniformName(parts[1])}{component}", Bezier(keys));
          break;
        default:
          throw new InvalidDataException($"the curve of {attribute} (class {curve.Text("classID")}) is not converted");
      }
    }
    var length = Number(clip.Map("m_AnimationClipSettings"), "m_StopTime");
    return $"[gd_resource type=\"Animation\" format=3]\n\n[resource]\nlength = {Text(length)}\n{(loops ? "loop_mode = 1\n" : "")}{tracks}";
  }

  static string Bezier(List<Key> keys) {
    if (keys.All(k => k.Value == keys[0].Value && (k.In == 0 || !double.IsFinite(k.In)) && (k.Out == 0 || !double.IsFinite(k.Out)))) {
      keys = [keys[0] with { In = 0, Out = 0 }];
    }
    const double Step = 0.0005;
    var steps = new List<Key>();
    for (var i = 0; i < keys.Count; ++i) {
      var key = keys[i];
      var isStep = i > 0 && (!double.IsFinite(key.In) || !double.IsFinite(keys[i - 1].Out));
      if (isStep && steps[^1].Value != key.Value) {
        steps.Add(new Key(key.Time - Step, steps[^1].Value, 0, 0));   // holds the value until the step
      }
      steps.Add(new Key(key.Time, key.Value, isStep || !double.IsFinite(key.In) ? 0 : key.In, double.IsFinite(key.Out) ? key.Out : 0));
    }
    var points = new List<double>();
    for (var i = 0; i < steps.Count; ++i) {
      var key = steps[i];
      var before = i > 0 ? (key.Time - steps[i - 1].Time) / 3 : 0;
      var after = i < steps.Count - 1 ? (steps[i + 1].Time - key.Time) / 3 : 0;
      points.AddRange([key.Value, -before, -before * key.In, after, after * key.Out]);
    }
    return $"\"handle_modes\": PackedInt32Array({string.Join(", ", steps.Select(_ => "0"))}),\n\"points\": PackedFloat32Array({string.Join(", ", points.Select(Text))}),\n"
      + $"\"times\": PackedFloat32Array({string.Join(", ", steps.Select(k => Text(k.Time)))})";
  }
}
