namespace Unity2Godot;

using System.Globalization;
using System.Numerics;
using System.Text;

/// <summary>A Unity transform relative to its parent. Quaternions are Unity's, so <c>*</c> composes as Unity does.</summary>
readonly record struct Pose(Vector3 Position, Quaternion Rotation, Vector3 Scale) {
  public static readonly Pose Identity = new(Vector3.Zero, Quaternion.Identity, Vector3.One);

  public static Pose Read(YamlMap transform) => new(
    Vector(transform.Map("m_LocalPosition")),
    Quaternion.Normalize(new Quaternion(Number(transform.Map("m_LocalRotation"), "x"), Number(transform.Map("m_LocalRotation"), "y"),
      Number(transform.Map("m_LocalRotation"), "z"), Number(transform.Map("m_LocalRotation"), "w"))),
    Vector(transform.Map("m_LocalScale")));

  static Vector3 Vector(YamlMap map) => new(Number(map, "x"), Number(map, "y"), Number(map, "z"));
  static float Number(YamlMap map, string key) => float.Parse(map.Text(key), CultureInfo.InvariantCulture);

  public static Pose operator *(Pose parent, Pose child) =>
    new(parent.Point(child.Position), Quaternion.Normalize(parent.Rotation * child.Rotation), parent.Scale * child.Scale);

  public Vector3 Point(Vector3 local) => Position + Vector3.Transform(local * Scale, Rotation);
  public Vector3 InversePoint(Vector3 world) => Vector3.Transform(world - Position, Quaternion.Conjugate(Rotation)) / Scale;
}

/// <summary>
/// The text of a <c>.tscn</c>: resources in the order of their first use, then the nodes. Unity's numbers are written
/// unchanged: Quantum's coordinates are Godot's one to one, so the level is the mirror image of Unity's view of it.
/// </summary>
sealed class SceneText {
  readonly List<string> _external = new();
  readonly Dictionary<string, string> _externalIds = new(StringComparer.Ordinal);
  readonly StringBuilder _internal = new();
  readonly StringBuilder _nodes = new();
  readonly StringBuilder _editable = new();
  int _internalCount;

  public string External(string type, string path) {
    if (!_externalIds.TryGetValue(path, out var id)) {
      _externalIds.Add(path, id = $"{_externalIds.Count + 1}_{Path.GetFileNameWithoutExtension(path)}".Replace(' ', '_'));
      _external.Add($"[ext_resource type=\"{type}\" path=\"{path}\" id=\"{id}\"]\n");
    }
    return $"ExtResource(\"{id}\")";
  }

  public string Internal(string type, string properties, string id = null) {
    id ??= $"{type}_{++_internalCount}";
    _internal.Append($"[sub_resource type=\"{type}\" id=\"{id}\"]\n{properties}\n");
    return $"SubResource(\"{id}\")";
  }

  /// <summary>A node; <paramref name="parent"/> is null for the root and "." for its children.</summary>
  public void Node(string name, string type, string parent, string properties = "", string instance = null, params string[] nodePaths) {
    _nodes.Append($"\n[node name=\"{name}\"");
    if (type != null) {
      _nodes.Append($" type=\"{type}\"");
    }
    if (parent != null) {
      _nodes.Append($" parent=\"{parent}\"");
    }
    if (nodePaths.Length > 0) {
      _nodes.Append($" node_paths=PackedStringArray({string.Join(", ", nodePaths.Select(p => $"\"{p}\""))})");
    }
    if (instance != null) {
      _nodes.Append($" instance={instance}");
    }
    _nodes.Append("]\n").Append(properties);
  }

  /// <summary>Lets the editor show and keep changes to the children of an instanced scene.</summary>
  public void Editable(string path) => _editable.Append($"\n[editable path=\"{path}\"]\n");

  public void Raw(string text) => _nodes.Append(text);

  public override string ToString() =>
    "[gd_scene format=3]\n\n" + string.Concat(_external) + (_internal.Length > 0 ? "\n" : "") + _internal.ToString().TrimEnd('\n') + "\n" + _nodes + _editable;

  public static string Child(string parent, string name) => parent == "." ? name : $"{parent}/{name}";

  public static string Number(float value) {
    var rounded = Math.Round((double)value, 6) + 0.0;   // + 0.0 turns -0 into 0
    return rounded.ToString("0.######", CultureInfo.InvariantCulture);
  }

  public static string Vector(Vector3 v) => $"Vector3({Number(v.X)}, {Number(v.Y)}, {Number(v.Z)})";

  /// <summary>The <c>transform</c> property, or nothing for the identity.</summary>
  public static string Transform(Pose pose) {
    if (pose == Pose.Identity) {
      return "";
    }
    var x = Vector3.Transform(Vector3.UnitX, pose.Rotation) * pose.Scale.X;
    var y = Vector3.Transform(Vector3.UnitY, pose.Rotation) * pose.Scale.Y;
    var z = Vector3.Transform(Vector3.UnitZ, pose.Rotation) * pose.Scale.Z;
    var p = pose.Position;
    var numbers = new[] { x.X, y.X, z.X, x.Y, y.Y, z.Y, x.Z, y.Z, z.Z, p.X, p.Y, p.Z };
    return $"transform = Transform3D({string.Join(", ", numbers.Select(Number))})\n";
  }
}
