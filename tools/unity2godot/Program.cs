using System.Text;
using System.Text.RegularExpressions;
using Quantum;
using Unity2Godot;

// dotnet run -- <Unity sample folder> [<Godot project folder>] [--force]
// See README.md. The exit code is 0 when everything was converted.

// --force overwrites every existing scene, --force=<text> those whose path contains the text.
var force = args.Where(a => a == "--force" || a.StartsWith("--force=", StringComparison.Ordinal)).Select(a => a.Length > 8 ? a[8..] : "").ToList();
var folders = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
if (folders.Length is 0 or > 2 || !Directory.Exists(folders[0])) {
  Console.Error.WriteLine("usage: dotnet run -- <com.photonengine.quantum-skills>/Samples~/Arena [<Godot project folder>] [--force[=<text>]]");
  return 2;
}
const string Target = "res://Arena/";
const string LevelPath = "Scenes/Arena.unity";
const string LevelMap = "Scenes/Arena/ArenaMap.asset";
const string AimIndicator = "Prefabs/UI/AimIndicator.prefab";
const string ParticlePack = "3rdParty/Kenney-ParticlePack";
const string LitShader = "933532a4fcc9baf4fa0491de14d08ed7";   // Universal Render Pipeline/Lit
const string LevelMapMesh = "Scenes/Arena/ArenaMap_mesh.asset";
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
var converted = new HashSet<string>(StringComparer.Ordinal);

void Write(string resPath, string text, string kind, bool overwrite = true) {
  var path = Path.Combine(projectFolder, resPath["res://".Length..]);
  counts[kind] = counts.GetValueOrDefault(kind) + 1;
  if (!overwrite && !force.Any(f => resPath.Contains(f, StringComparison.Ordinal)) && File.Exists(path)) {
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
  if (path is LevelMap or LevelMapMesh) {
    return;   // the level bakes them itself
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

bool IsEffect(string path) => path.EndsWith(".prefab", StringComparison.Ordinal)
  && (path == AimIndicator || (path.StartsWith("Examples/", StringComparison.Ordinal) && Path.GetFileName(path).Contains("-VFX", StringComparison.Ordinal)));

void Try(string path, Action convert) {
  try {
    convert();
  } catch (Exception e) {
    ++errors;
    Console.Error.WriteLine($"error: {path}: {e.Message}");
  }
}

// The model of a prefab, imported by Godot: the FBX with its material and the material's texture.
void CopyModel(string model) {
  var meta = File.ReadAllText(Path.Combine(project.Root, model + ".meta"));
  var materials = new List<string>();
  foreach (Match match in Regex.Matches(meta, @"type: UnityEngine:Material\s+assembly: \S+\s+name: (.*)\s+second: \{fileID: \d+, guid: (\w+)")) {
    var material = project.PathOf(new YamlMap { ["guid"] = match.Groups[2].Value });
    ConvertLitMaterial(material);
    var path = project.GodotPath(material);
    materials.Add($"\"{match.Groups[1].Value}\": {{\"use_external/enabled\": true, \"use_external/path\": \"{path}\"}}");
  }
  Copy(model, "model");
  // fbx/importer 0 is Godot's own (ufbx). Godot completes the file on import.
  Write(project.GodotPath(model) + ".import", "[remap]\n\nimporter=\"scene\"\ntype=\"PackedScene\"\n\n[deps]\n\n"
    + $"source_file=\"{project.GodotPath(model)}\"\n\n[params]\n\nanimation/import=false\n_subresources={{\"materials\": {{{string.Join(", ", materials)}}}}}\n"
    + "fbx/importer=0\nfbx/allow_geometry_helper_nodes=false\nfbx/embedded_image_handling=0\nfbx/naming_version=2\n", "model import settings", overwrite: false);
}

void Copy(string path, string kind) {
  var target = Path.Combine(projectFolder, GodotFile(path)["res://".Length..]);
  Directory.CreateDirectory(Path.GetDirectoryName(target)!);
  if (!File.Exists(target)) {
    File.WriteAllBytes(target, File.ReadAllBytes(Path.Combine(project.Root, path)));
    counts[kind] = counts.GetValueOrDefault(kind) + 1;
  }
}

// The FBX files name their textures in a lower case folder.
string GodotFile(string path) => project.GodotPath(path).Replace("/Textures/", "/textures/");

void ConvertLitMaterial(string path) {
  if (!converted.Add(path)) {
    return;
  }
  var saved = project.Documents(path).Single(d => d.TypeName == "Material").Body.Map("m_SavedProperties");
  YamlMap Entry(string list, string name) => saved.List(list).Cast<YamlMap>().Single(e => e.Has(name));
  float Number(string name) => float.Parse(Entry("m_Floats", name).Text(name), System.Globalization.CultureInfo.InvariantCulture);
  var map = Entry("m_TexEnvs", "_BaseMap").Map("_BaseMap").Map("m_Texture");
  if (UnityProject.IsNull(map)) {
    var color = Entry("m_Colors", "_BaseColor").Map("_BaseColor");
    Write(project.GodotPath(path), $"[gd_resource type=\"StandardMaterial3D\" format=3]\n\n[resource]\nalbedo_color = Color({string.Join(", ", new[] { "r", "g", "b", "a" }.Select(c => UnityCurve.Text(UnityCurve.Number(color, c))))})\n"
      + $"metallic = {SceneText.Number(Number("_Metallic"))}\nroughness = {SceneText.Number(1 - Number("_Smoothness"))}\n", "lit material", overwrite: false);
    return;
  }
  var texture = project.PathOf(map);
  Copy(texture, "texture");
  Write(project.GodotPath(path), $"[gd_resource type=\"StandardMaterial3D\" format=3]\n\n[ext_resource type=\"Texture2D\" path=\"{GodotFile(texture)}\" id=\"1_texture\"]\n\n"
    + $"[resource]\nalbedo_texture = ExtResource(\"1_texture\")\nmetallic = {SceneText.Number(Number("_Metallic"))}\nroughness = {SceneText.Number(1 - Number("_Smoothness"))}\n", "lit material", overwrite: false);
}

Try(LevelPath, () => {
  var level = new LevelScene(project, LevelPath, LevelMap);
  foreach (var prefab in level.ModelPrefabs) {
    CopyModel(level.ModelOf(prefab));
    var license = Path.Combine(prefab.Split('/')[0], prefab.Split('/')[1], "License.txt");
    Copy(license, "license");
    Write(project.GodotPath(prefab), level.ConvertPrefab(prefab), "model scene", overwrite: false);
  }
  Write(project.GodotPath(LevelPath), level.Convert(), "level", overwrite: false);
});

// The effects: their scenes, then what the scenes use.
var resources = new VfxResources();

void CopyVfxTexture(string path) {
  if (!converted.Add(path)) {
    return;
  }
  var target = project.GodotPath(path);
  var file = Path.Combine(projectFolder, target["res://".Length..]);
  if (!File.Exists(file)) {
    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
    File.WriteAllBytes(file, File.ReadAllBytes(Path.Combine(project.Root, path)));
    counts["effect texture"] = counts.GetValueOrDefault("effect texture") + 1;
  }
  // Godot completes the file on import.
  Write(target + ".import", "[remap]\n\nimporter=\"texture\"\ntype=\"CompressedTexture2D\"\n\n[deps]\n\n"
    + $"source_file=\"{target}\"\n\n[params]\n\ncompress/mode=2\nmipmaps/generate=true\ndetect_3d/compress_to=0\n", "texture import settings", overwrite: false);
}

void ConvertVfxResources() {
  foreach (var path in resources.Materials) {
    Try(path, () => {
      var shader = project.Documents(path).Single(d => d.TypeName == "Material").Body.Map("m_Shader");
      if (shader.Text("guid") == LitShader) {
        ConvertLitMaterial(path);
      } else {
        Write(project.GodotPath(path), VfxMaterial.Convert(project, projectFolder, path, project.PathOf(shader), CopyVfxTexture), "effect material", overwrite: false);
      }
    });
  }
  foreach (var path in resources.Meshes) {
    Try(path, () => {
      Write(project.GodotPath(path), VfxMesh.Convert(project.Documents(path).Single(d => d.TypeName == "Mesh").Body), "effect mesh", overwrite: false);
      Write(project.GodotPath(path) + ".import", VfxMesh.ImportSettings(project.GodotPath(path)), "mesh import settings", overwrite: false);
    });
  }
  foreach (var (path, loops) in resources.Clips) {
    Try(path, () => Write(project.GodotPath(path), UnityCurve.Clip(project.Documents(path).Single().Body, loops), "effect clip", overwrite: false));
  }
  if (Directory.Exists(Path.Combine(projectFolder, project.GodotPath(ParticlePack)["res://".Length..]))) {
    Copy(ParticlePack + "/License.txt", "license");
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
    Try(path, () => Write(project.GodotPath(prefab), EntityScene.Convert(project, prefab, resources), "entity prototype scene", overwrite: false));
  } else if (IsEffect(path)) {
    Try(path, () => Write(project.GodotPath(path), VfxScene.Convert(project, path, resources), "effect scene", overwrite: false));
  }
}
// The UI. GameUI changes the values of the prefabs in it.
const string GameUi = "Prefabs/UI/GameUI.prefab";
const string MenuUi = "Prefabs/UI/MenuUI.prefab";

// The pictures are drawn smaller than they are, so they get mipmaps.
void CopyUiTexture(string path) {
  if (!converted.Add(path)) {
    return;
  }
  Copy(path, "UI texture");
  var target = project.GodotPath(path);
  Write(target + ".import", "[remap]\n\nimporter=\"texture\"\ntype=\"CompressedTexture2D\"\n\n[deps]\n\n"
    + $"source_file=\"{target}\"\n\n[params]\n\ncompress/mode=0\nmipmaps/generate=true\nprocess/fix_alpha_border=true\ndetect_3d/compress_to=0\n", "texture import settings", overwrite: false);
}

void ConvertUi(string path, string outer = null) {
  Try(path, () => Write(project.GodotPath(path), UiScene.Convert(project, path, CopyUiTexture, outer), "UI scene", overwrite: false));
}

foreach (var name in new[] { "UISkillSlot", "UISkillSlotStance", "UIAuraIcon", "UIFloatingText", "UITooltip", "EntityUI" }) {
  ConvertUi($"Prefabs/UI/{name}.prefab");
}
foreach (var name in new[] { "UICastBar", "UIPlayerFrame", "UISkillBar", "UISkillPicker", "UIControls" }) {
  ConvertUi($"Prefabs/UI/{name}.prefab", GameUi);
}
ConvertUi(GameUi);
// The menu is the starter's (Common/GameMenu.tscn); only the choice of the character is Unity's.
Try(MenuUi, () => Write("res://Arena/Prefabs/UI/MenuCharacters.tscn", UiScene.Convert(project, MenuUi, CopyUiTexture, part: "Avatars"), "UI scene", overwrite: false));
CopyUiTexture("Textures/UI/SettingMenu.png");
foreach (var (_, path) in project.Files) {
  if (path.StartsWith("Examples/", StringComparison.Ordinal) && path.EndsWith("-Icon.png", StringComparison.Ordinal)
      || path.StartsWith("Textures/Avatars/", StringComparison.Ordinal) && path.EndsWith(".png", StringComparison.Ordinal)) {
    Try(path, () => CopyUiTexture(path));   // the skills and auras refer to them by path
  }
}

// The players' and dummies' scenes, which use it, were made by hand.
resources.Materials.Add("Materials/VFX/VFX-Overlay-Hit.mat");
ConvertVfxResources();
File.WriteAllText(Path.Combine(projectFolder, "tools/unity2godot/guid-map.tsv"), map.ToString());

foreach (var (kind, count) in counts) {
  Console.WriteLine($"{count,4}  {kind}");
}
if (kept > 0) {
  Console.WriteLine($"{kept} existing scenes and import settings kept (--force overwrites them)");
}
Console.WriteLine(errors == 0 ? "done" : $"{errors} errors");
return errors == 0 ? 0 : 1;
