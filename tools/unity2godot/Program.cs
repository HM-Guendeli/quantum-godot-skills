using System.Text;
using System.Text.RegularExpressions;
using Quantum;
using Unity2Godot;

// dotnet run -- <Unity sample folder> [<Godot project folder>] [--force]
// See README.md. The exit code is 0 when everything was converted.

var force = args.Contains("--force");
var folders = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
if (folders.Length is 0 or > 2 || !Directory.Exists(folders[0])) {
  Console.Error.WriteLine("usage: dotnet run -- <com.photonengine.quantum-skills>/Samples~/Arena [<Godot project folder>] [--force]");
  return 2;
}
const string Target = "res://Arena/";
var projectFolder = Path.GetFullPath(folders.Length > 1 ? folders[1] : "../..");
if (!File.Exists(Path.Combine(projectFolder, "project.godot"))) {
  Console.Error.WriteLine($"{projectFolder} has no project.godot");
  return 2;
}

Frame.InitStatic();
var project = new UnityProject(Path.GetFullPath(folders[0]), Target);
var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
var errors = 0;
var kept = 0;

void Write(string resPath, string text, string kind, bool overwrite = true) {
  var path = Path.Combine(projectFolder, resPath["res://".Length..]);
  counts[kind] = counts.GetValueOrDefault(kind) + 1;
  if (!overwrite && !force && File.Exists(path)) {
    ++kept;
    return;
  }
  Directory.CreateDirectory(Path.GetDirectoryName(path)!);
  File.WriteAllText(path, text);
}

string Resource(string scriptClass, string script, string head, PropertyWriter writer) {
  var format = writer.NeedsFormat4 ? 4 : 3;
  return $"[gd_resource type=\"Resource\" script_class=\"{scriptClass}\" format={format}]\n\n"
    + $"[ext_resource type=\"Script\" path=\"{script}\" id=\"1_script\"]\n\n[resource]\nscript = ExtResource(\"1_script\")\n{head}{writer.Text}";
}

void ConvertAsset(string path) {
  if (!File.ReadLines(Path.Combine(project.Root, path)).First().StartsWith("%YAML", StringComparison.Ordinal)) {
    return;
  }
  var script = Regex.Match(File.ReadAllText(Path.Combine(project.Root, path)), @"m_EditorClassIdentifier: \S*::(\S+)").Groups[1].Value;
  if (script == "SkillsArena.ReadMe") {
    ConvertReadMe(path);
    return;
  }
  var isSessionConfig = script == "Quantum.QuantumDeterministicSessionConfigAsset";
  var type = script.Length > 0 ? PropertyWriter.FindType(script) : null;
  if (!isSessionConfig && (type == null || !typeof(AssetObject).IsAssignableFrom(type))) {
    return;   // meshes, render pipeline settings, the font
  }
  var body = project.Documents(path).Single().Body;
  var writer = new PropertyWriter(project, path, body);
  if (isSessionConfig) {
    writer.Object(typeof(Photon.Deterministic.DeterministicSessionConfig), body.Map("Config"), "Config/");
    Write(project.GodotPath(path), Resource("QuantumSessionConfig", "res://addons/quantum/Runtime/QuantumSessionConfig.cs", "", writer), "QuantumSessionConfig");
    return;
  }
  writer.Object(type, body, "");
  writer.CheckReferences();
  var head = $"AssetType = \"{type.FullName}\"\nGuid = {body.Map("Identifier").Map("Guid").Text("Value")}\n";
  Write(project.GodotPath(path), Resource("QuantumAsset", "res://addons/quantum/Runtime/Assets/QuantumAsset.cs", head, writer), type.FullName);
}

string ReadMePath(string path) => Path.ChangeExtension(project.GodotPath(path), ".md");

void ConvertReadMe(string path) {
  var body = project.Documents(path).Single().Body;
  var text = new StringBuilder($"# {body.Text("Title")}\n\n");
  text.Append(Regex.Replace(body.Text("Text").Trim(), "^#", "##", RegexOptions.Multiline)).Append('\n');
  var links = new List<string>();
  foreach (var (key, label) in new[] { ("Previous", "Previous"), ("Next", "Next") }) {
    if (body.Map(key) is { } reference && !UnityProject.IsNull(reference)) {
      var other = project.PathOf(reference);
      var link = Path.GetRelativePath(Path.GetDirectoryName(path)!, Path.ChangeExtension(other, ".md")).Replace('\\', '/').Replace(" ", "%20");
      links.Add($"{label}: [{project.Documents(other).Single().Body.Text("Title")}]({link})");
    }
  }
  if (links.Count > 0) {
    text.Append("\n---\n\n").Append(string.Join(" | ", links)).Append('\n');
  }
  Write(ReadMePath(path), text.ToString(), "ReadMe");
}

void Try(string path, Action convert) {
  try {
    convert();
  } catch (Exception e) {
    ++errors;
    Console.Error.WriteLine($"error: {path}: {e.Message}");
  }
}

var map = new StringBuilder("# Unity GUID\tfile in the Unity sample\tits place in this project (planned until converted)\n");
foreach (var (guid, path) in project.Files) {
  map.Append(guid).Append('\t').Append(path).Append('\t').Append(project.GodotPath(path)).Append('\n');
  if (path.EndsWith(".asset", StringComparison.Ordinal)) {
    Try(path, () => ConvertAsset(path));
  } else if (path.EndsWith(".qprototype", StringComparison.Ordinal)) {
    var prefab = path.Replace("EntityPrototype.qprototype", ".prefab");
    // A scene gets its visuals by hand, so an existing one is kept unless --force is given.
    Try(path, () => Write(project.GodotPath(prefab), EntityScene.Convert(project, prefab), "entity prototype scene", overwrite: false));
  }
}
File.WriteAllText(Path.Combine(projectFolder, "tools/unity2godot/guid-map.tsv"), map.ToString());

foreach (var (kind, count) in counts) {
  Console.WriteLine($"{count,4}  {kind}");
}
if (kept > 0) {
  Console.WriteLine($"{kept} existing scenes kept (--force overwrites them)");
}
Console.WriteLine(errors == 0 ? "done" : $"{errors} errors");
return errors == 0 ? 0 : 1;
