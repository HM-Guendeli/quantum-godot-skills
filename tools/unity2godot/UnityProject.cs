namespace Unity2Godot;

using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// The Unity sample folder: its GUID map (step 0 of the asset plan), and references resolved to what Godot uses in
/// their place: a <c>res://</c> path, or the name of an animation clip.
/// </summary>
sealed class UnityProject {
  static readonly Regex MetaGuid = new(@"^guid: ([0-9a-f]{32})", RegexOptions.Multiline);
  static readonly Regex ClipName = new(@"^    - serializedVersion: \d+\n      name: (.*)$", RegexOptions.Multiline);

  /// <summary>The folder of the mesh assets that the effects use.</summary>
  public const string VfxMeshes = "Models/VFX/";

  readonly string _godotRoot;
  readonly Dictionary<string, string> _pathByGuid = new(StringComparer.Ordinal);
  readonly Dictionary<string, List<UnityDocument>> _documents = new(StringComparer.Ordinal);
  readonly Dictionary<string, Dictionary<string, string>> _clips = new(StringComparer.Ordinal);

  public readonly string Root;

  public UnityProject(string root, string godotRoot) {
    Root = root;
    _godotRoot = godotRoot;
    foreach (var meta in Directory.EnumerateFiles(root, "*.meta", SearchOption.AllDirectories)) {
      var path = meta[..^".meta".Length];
      if (File.Exists(path)) {
        _pathByGuid.Add(MetaGuid.Match(File.ReadAllText(meta)).Groups[1].Value, Relative(path));
      }
    }
  }

  public IEnumerable<(string Guid, string Path)> Files => _pathByGuid.Select(p => (p.Key, p.Value)).OrderBy(p => p.Value, StringComparer.Ordinal);

  public string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

  public List<UnityDocument> Documents(string relativePath) {
    if (!_documents.TryGetValue(relativePath, out var documents)) {
      _documents.Add(relativePath, documents = UnityYaml.Load(Path.Combine(Root, relativePath)));
    }
    return documents;
  }

  /// <summary>Where the converted file of a Unity file goes: the same folders, with the Godot extension.</summary>
  public string GodotPath(string relativePath) {
    var extension = Path.GetExtension(relativePath) switch {
      ".asset" when relativePath.StartsWith(VfxMeshes, StringComparison.Ordinal) => ".obj",
      ".asset" or ".mat" or ".anim" or ".controller" => ".tres",
      ".prefab" or ".unity" => ".tscn",
      ".shader" => ".gdshader",
      ".hlsl" => ".gdshaderinc",
      var same => same,
    };
    return _godotRoot + Path.ChangeExtension(relativePath, extension);
  }

  public static bool IsNull(YamlMap reference) => reference.Text("fileID") == "0";

  public string PathOf(YamlMap reference) {
    var guid = reference.Text("guid") ?? throw new InvalidDataException("a reference inside the same file cannot become a path");
    return _pathByGuid.TryGetValue(guid, out var path) ? path : throw new InvalidDataException($"no file of the sample has the GUID {guid}");
  }

  /// <summary>The text that replaces a reference to a Unity object in a config: empty, a clip name, or a path.</summary>
  public string Describe(YamlMap reference) {
    if (IsNull(reference)) {
      return "";
    }
    var path = PathOf(reference);
    return path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) ? Clip(path, reference.Text("fileID")) : GodotPath(path);
  }

  /// <summary>
  /// The clip of an FBX with a local file ID. Unity derives the ID from the name, xxHash64("Type:AnimationClip->" + name + "0"),
  /// so the clip names in the FBX's .meta file identify it.
  /// </summary>
  string Clip(string path, string fileId) {
    if (!_clips.TryGetValue(path, out var names)) {
      names = new Dictionary<string, string>();
      foreach (Match match in ClipName.Matches(File.ReadAllText(Path.Combine(Root, path + ".meta")).Replace("\r\n", "\n"))) {
        var name = match.Groups[1].Value;
        names[((long)Hash64($"Type:AnimationClip->{name}0")).ToString()] = name;
      }
      _clips.Add(path, names);
    }
    return names.TryGetValue(fileId, out var clip) ? clip : throw new InvalidDataException($"{path} has no clip with the file ID {fileId}");
  }

  /// <summary>xxHash64 with seed 0.</summary>
  public static ulong Hash64(string text) {
    const ulong P1 = 11400714785074694791, P2 = 14029467366897019727, P3 = 1609587929392839161, P4 = 9650029242287828579, P5 = 2870177450012600261;
    static ulong Rotate(ulong x, int r) => (x << r) | (x >> (64 - r));
    static ulong Round(ulong acc, ulong value) => Rotate(acc + value * P2, 31) * P1;

    ReadOnlySpan<byte> data = Encoding.UTF8.GetBytes(text);
    var length = (ulong)data.Length;
    ulong hash;
    if (data.Length >= 32) {
      ulong a = unchecked(P1 + P2), b = P2, c = 0, d = unchecked(0 - P1);
      for (; data.Length >= 32; data = data[32..]) {
        a = Round(a, BinaryPrimitives.ReadUInt64LittleEndian(data));
        b = Round(b, BinaryPrimitives.ReadUInt64LittleEndian(data[8..]));
        c = Round(c, BinaryPrimitives.ReadUInt64LittleEndian(data[16..]));
        d = Round(d, BinaryPrimitives.ReadUInt64LittleEndian(data[24..]));
      }
      hash = Rotate(a, 1) + Rotate(b, 7) + Rotate(c, 12) + Rotate(d, 18);
      foreach (var lane in new[] { a, b, c, d }) {
        hash = (hash ^ Round(0, lane)) * P1 + P4;
      }
    } else {
      hash = P5;
    }
    hash += length;
    for (; data.Length >= 8; data = data[8..]) {
      hash = Rotate(hash ^ Round(0, BinaryPrimitives.ReadUInt64LittleEndian(data)), 27) * P1 + P4;
    }
    for (; data.Length >= 4; data = data[4..]) {
      hash = Rotate(hash ^ BinaryPrimitives.ReadUInt32LittleEndian(data) * P1, 23) * P2 + P3;
    }
    foreach (var value in data) {
      hash = Rotate(hash ^ value * P5, 11) * P1;
    }
    hash = (hash ^ (hash >> 33)) * P2;
    hash = (hash ^ (hash >> 29)) * P3;
    return hash ^ (hash >> 32);
  }
}
