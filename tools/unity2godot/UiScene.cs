namespace Unity2Godot;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// A UI prefab as a Godot scene: the same objects with the same names, rectangles, sprites, texts and colors. Unity's y
/// axis points up and Godot's down. The scripts have the names and fields of Unity's, so their values are copied and
/// their references become node paths. A prefab nested in another one gets the values that the outer one changes.
/// </summary>
sealed class UiScene {
  const string Scripts = "res://Arena/Scripts/View/UI/";
  const string Theme = "res://Common/UITheme.tres";
  const float ReferencePixelsPerUnit = 100;   // of the canvas scalers
  /// <summary>Texels per em of the TextMesh Pro font.</summary>
  const float FontSamplingSize = 80;
  /// <summary>Godot's outline_size is four times the width of the visible outline.</summary>
  const float OutlineSizePerWidth = 4;

  /// <summary>Fields without a use in Godot. A field that is not here must exist in the Godot script.</summary>
  static readonly Dictionary<string, HashSet<string>> SkippedFields = new() {
    ["GameUI"] = new() { "Updater", "UseFindUpdater", "MenuButton", "TouchLook" },   // the menu's corner button is the menu button
    ["UIHitIndicator"] = new() { "Image" },   // the node itself
    ["UICastBar"] = new() { "Group", "FillImage" },
    ["EntityUI"] = new() { "Updater", "UseFindUpdater", "Canvas" },
    ["UITooltip"] = new() { "Group" },
    ["MenuCharacter"] = new() { "Button", "Prototype" },
  };

  /// <summary>Scripts that take the mouse for all their children.</summary>
  static readonly HashSet<string> PointerHandlers = new() { "UISkillSlot", "UIAuraIcon", "UnityEngine.UI.Button" };

  readonly UnityProject _project;
  readonly string _path;
  readonly List<UnityDocument> _documents;
  readonly Dictionary<string, UnityDocument> _byId;
  readonly Dictionary<string, string> _nodePaths = new(StringComparer.Ordinal);   // by the file ID of a GameObject or prefab instance
  readonly SceneText _scene = new();
  readonly Action<string> _useTexture;
  string _italicFont;
  string _spacedFont;

  UiScene(UnityProject project, string path, List<UnityDocument> documents, Action<string> useTexture) {
    _project = project;
    _path = path;
    _documents = documents;
    _byId = documents.ToDictionary(d => d.FileId);
    _useTexture = useTexture;
  }

  Exception Error(string message) => new InvalidDataException($"{_path}: {message}");

  /// <summary>Converts a prefab, or the object <paramref name="part"/> in it.</summary>
  /// <param name="outer">The prefab that contains this one and changes its values, or null.</param>
  public static string Convert(UnityProject project, string path, Action<string> useTexture, string outer = null, string part = null) {
    var changes = outer == null ? null : project.Documents(outer).Single(d => d.TypeName == "PrefabInstance" && project.PathOf(d.Body.Map("m_SourcePrefab")) == path).Body;
    return new UiScene(project, path, Load(project, path, changes), useTexture).Convert(part);
  }

  static List<UnityDocument> Load(UnityProject project, string path, YamlMap instance) {
    var documents = UnityYaml.Load(Path.Combine(project.Root, path));
    if (documents.All(d => d.Stripped || d.TypeName == "PrefabInstance") && documents.Count(d => d.TypeName == "PrefabInstance") == 1) {
      // A variant of another prefab.
      var source = documents.Single(d => d.TypeName == "PrefabInstance").Body;
      documents = Load(project, project.PathOf(source.Map("m_SourcePrefab")), source);
    }
    if (instance == null) {
      return documents;
    }
    foreach (YamlMap change in instance.Map("m_Modification").List("m_Modifications")) {
      var keys = change.Text("propertyPath").Split('.');
      var map = documents.SingleOrDefault(d => d.FileId == change.Map("target").Text("fileID"))?.Body;
      if (map == null || keys.Contains("Array")) {
        continue;
      }
      foreach (var key in keys[..^1]) {
        map = map.Map(key) ?? throw new InvalidDataException($"{path} has no {change.Text("propertyPath")}");
      }
      var isReference = map[keys[^1]] is YamlMap old && old.Has("fileID");
      map[keys[^1]] = isReference ? change.Map("objectReference") : change.Text("value");
    }
    return documents;
  }

  string Convert(string part) {
    var root = _documents.Single(d => !d.Stripped && d.TypeName is "Transform" or "RectTransform" && !d.Stripped
      && (part == null ? UnityProject.IsNull(d.Body.Map("m_Father")) : ObjectOf(d).Body.Text("m_Name") == part));
    var name = part == null ? Path.GetFileNameWithoutExtension(_path) : ObjectOf(root).Body.Text("m_Name");
    if (name == "EntityUI") {
      WorldCanvas(root);
    } else if (name is "GameUI" or "UITooltip") {
      Paths(root, "Canvas", "");
      ScreenCanvas(root, name);
    } else {
      Paths(root, "", "");
      Node(root, name, null, "", isRoot: true);
    }
    return _scene.ToString();
  }

  // Objects and references

  UnityDocument ObjectOf(UnityDocument component) => _byId[component.Body.Map("m_GameObject").Text("fileID")];

  List<UnityDocument> ComponentsOf(UnityDocument transform) => ObjectOf(transform).Body.List("m_Component").Cast<YamlMap>()
    .Select(c => _byId[c.Map("component").Text("fileID")]).ToList();

  IEnumerable<UnityDocument> Children(UnityDocument transform) => transform.Body.List("m_Children")?.Cast<YamlMap>().Select(c => _byId[c.Text("fileID")]) ?? Array.Empty<UnityDocument>();

  string InstanceName(UnityDocument stripped) => Path.GetFileNameWithoutExtension(_project.PathOf(_byId[stripped.Body.Map("m_PrefabInstance").Text("fileID")].Body.Map("m_SourcePrefab")));

  void Paths(UnityDocument transform, string path, string canvas) {
    if (transform.Stripped) {
      _nodePaths[transform.Body.Map("m_PrefabInstance").Text("fileID")] = path;
      return;
    }
    _nodePaths[ObjectOf(transform).FileId] = path;
    foreach (var child in Children(transform)) {
      var name = child.Stripped ? InstanceName(child) : ObjectOf(child).Body.Text("m_Name");
      Paths(child, path.Length == 0 ? name : $"{path}/{name}", canvas);
    }
  }

  /// <summary>The node, from the root, for a referenced object or component.</summary>
  string NodeOf(string fileId) {
    var document = _byId[fileId];
    if (document.Stripped) {
      return _nodePaths[document.Body.Map("m_PrefabInstance").Text("fileID")];
    }
    if (document.TypeName == "GameObject") {
      return _nodePaths[fileId];
    }
    var path = _nodePaths[ObjectOf(document).FileId];
    return document.ScriptType == "SkillsArena.UITooltipTrigger" ? Join(path, "Tooltip") : path;
  }

  static string Join(string parent, string child) => parent.Length == 0 ? child : $"{parent}/{child}";

  static string Relative(string from, string to) {
    if (from == to) {
      return ".";
    }
    var a = from.Split('/', StringSplitOptions.RemoveEmptyEntries);
    var b = to.Split('/', StringSplitOptions.RemoveEmptyEntries);
    var same = 0;
    while (same < a.Length && same < b.Length && a[same] == b[same]) {
      ++same;
    }
    return string.Join('/', Enumerable.Repeat("..", a.Length - same).Concat(b[same..]));
  }

  // Values

  static float Number(YamlMap map, string key) => float.Parse(map.Text(key), CultureInfo.InvariantCulture);
  static string Text(float value) => SceneText.Number(value);
  static string Color(YamlMap c, float alpha = 1) => $"Color({Text(Number(c, "r"))}, {Text(Number(c, "g"))}, {Text(Number(c, "b"))}, {Text(Number(c, "a") * alpha)})";
  static string HexColor(string hex) => $"Color({string.Join(", ", new[] { 1, 3, 5 }.Select(i => Text(System.Convert.ToInt32(hex.Substring(i, 2), 16) / 255f)))}, 1)";
  static bool IsWhite(YamlMap c) => new[] { "r", "g", "b", "a" }.All(k => Number(c, k) == 1);

  string Texture(YamlMap reference) {
    var path = _project.PathOf(reference);
    _useTexture(path);
    return _scene.External("Texture2D", _project.GodotPath(path));
  }

  /// <summary>The fields of a script. Returns the names of those that are node paths.</summary>
  List<string> Fields(string script, YamlMap body, string node, StringBuilder properties) {
    var nodes = new List<string>();
    var skipped = SkippedFields.GetValueOrDefault(script);
    foreach (var key in body.Keys.SkipWhile(k => k != "m_EditorClassIdentifier").Skip(1)) {
      if (skipped?.Contains(key) == true) {
        continue;
      }
      switch (body[key]) {
        case YamlMap map when map.Has("fileID"):
          if (UnityProject.IsNull(map)) {
            break;
          }
          if (!map.Has("guid")) {
            nodes.Add(key);
            properties.Append($"{key} = NodePath(\"{Relative(node, NodeOf(map.Text("fileID")))}\")\n");
            break;
          }
          var path = _project.PathOf(map);
          properties.Append($"{key} = " + Path.GetExtension(path) switch {
            ".png" => Texture(map),
            ".prefab" => _scene.External("PackedScene", _project.GodotPath(path)),
            ".mat" => Color(MaterialColor(path)),   // of a text: its outline
            _ => throw Error($"{script}.{key} refers to {path}"),
          } + "\n");
          break;
        case YamlMap map when map.Has("r"):
          properties.Append($"{key} = {Color(map)}\n");
          break;
        case YamlMap map when map.Has("x") && !map.Has("z"):
          properties.Append($"{key} = Vector2({Text(Number(map, "x"))}, {Text(Number(map, "y"))})\n");
          break;
        case List<object> list when key == "Categories":
          properties.Append($"{key} = [{string.Join(", ", list.Cast<YamlMap>().Select(Category))}]\n");
          break;
        case string text when float.TryParse(text, CultureInfo.InvariantCulture, out var number):
          properties.Append($"{key} = {Text(number)}\n");
          break;
        case string text:
          properties.Append($"{key} = {Quoted(text)}\n");
          break;
        default:
          throw Error($"{script}.{key} is not converted");
      }
    }
    return nodes;
  }

  string Category(YamlMap category) {
    var skills = category.List("Skills").Cast<YamlMap>().Select(s => _scene.External("Resource", _project.GodotPath(_project.PathOf(s))));
    return _scene.Internal("Resource", $"script = {_scene.External("Script", Scripts + "UISkillCategory.cs")}\nName = {Quoted(category.Text("Name"))}\nSkills = [{string.Join(", ", skills)}]\n");
  }

  static string Quoted(string text) => $"\"{text.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";

  YamlMap Material(string path) => _project.Documents(path).Single(d => d.TypeName == "Material").Body.Map("m_SavedProperties");
  static YamlMap Saved(YamlMap saved, string list, string name) => saved.List(list).Cast<YamlMap>().Single(e => e.Has(name));
  YamlMap MaterialColor(string path) => Saved(Material(path), "m_Colors", "_OutlineColor").Map("_OutlineColor");

  // Nodes

  /// <summary>The anchors and offsets of a RectTransform.</summary>
  string Rect(UnityDocument transform, bool isRoot) {
    var body = transform.Body;
    if (transform.TypeName != "RectTransform") {
      throw Error($"{ObjectOf(transform).Body.Text("m_Name")} has no rectangle");
    }
    (float X, float Y) V(string key) => (Number(body.Map(key), "x"), Number(body.Map(key), "y"));
    var min = V("m_AnchorMin");
    var max = V("m_AnchorMax");
    var position = V("m_AnchoredPosition");
    var size = V("m_SizeDelta");
    var pivot = V("m_Pivot");
    var text = new StringBuilder();
    if (isRoot && min == max && position == (0, 0) && min == (0.5f, 0.5f)) {
      text.Append($"custom_minimum_size = Vector2({Text(size.X)}, {Text(size.Y)})\noffset_right = {Text(size.X)}\noffset_bottom = {Text(size.Y)}\n");   // a template: its place comes from the script
      return text.ToString();
    }
    text.Append("layout_mode = 1\nanchors_preset = -1\n");
    void Add(string name, float value) {
      if (Text(value) != "0") {
        text.Append($"{name} = {Text(value)}\n");
      }
    }
    Add("anchor_left", min.X);
    Add("anchor_top", 1 - max.Y);
    Add("anchor_right", max.X);
    Add("anchor_bottom", 1 - min.Y);
    Add("offset_left", position.X - size.X * pivot.X);
    Add("offset_top", -(position.Y + size.Y * (1 - pivot.Y)));
    Add("offset_right", position.X + size.X * (1 - pivot.X));
    Add("offset_bottom", -(position.Y - size.Y * pivot.Y));
    var scale = V("m_LocalScale");
    var rotation = body.Map("m_LocalRotation");
    var angle = -2 * MathF.Atan2(Number(rotation, "z"), Number(rotation, "w"));
    if (scale != (1, 1) || Text(angle) != "0" || ObjectOf(transform).Body.Text("m_Name") == "RechargeEdge") {
      if (min != max) {
        throw Error("a stretched rectangle with a scale or rotation");
      }
      text.Append($"pivot_offset = Vector2({Text(size.X * pivot.X)}, {Text(size.Y * (1 - pivot.Y))})\n");
      if (scale != (1, 1)) {
        text.Append($"scale = Vector2({Text(scale.X)}, {Text(scale.Y)})\n");
      }
      if (Text(angle) != "0") {
        text.Append($"rotation = {Text(angle)}\n");
      }
    }
    return text.ToString();
  }

  void Node(UnityDocument transform, string name, string parent, string path, bool isRoot = false, bool inHandler = false, string extra = "") {
    if (transform.Stripped) {
      var source = _project.PathOf(_byId[transform.Body.Map("m_PrefabInstance").Text("fileID")].Body.Map("m_SourcePrefab"));
      _scene.Node(name, null, parent, "layout_mode = 1\n", _scene.External("PackedScene", _project.GodotPath(source)));
      return;
    }
    var components = ComponentsOf(transform);
    UnityDocument Find(string type) => components.SingleOrDefault(c => c.ScriptType == type);
    var image = Find("UnityEngine.UI.Image");
    var rawImage = Find("UnityEngine.UI.RawImage");
    var text = Find("TMPro.TextMeshProUGUI");
    var button = Find("UnityEngine.UI.Button");
    var row = Find("UnityEngine.UI.HorizontalLayoutGroup");
    var tooltip = Find("SkillsArena.UITooltipTrigger");
    var script = components.SingleOrDefault(c => c.ScriptType.StartsWith("SkillsArena.", StringComparison.Ordinal) && c != tooltip);
    var scriptName = script?.ScriptType["SkillsArena.".Length..];

    var properties = new StringBuilder(ObjectOf(transform).Body.Text("m_IsActive") == "1" || isRoot ? "" : "visible = false\n");
    if (isRoot) {
      properties.Append($"theme = {_scene.External("Theme", Theme)}\n");
    }
    properties.Append(Rect(transform, isRoot));
    var nodePaths = new List<string>();
    var type = "Control";
    var builtInScript = (string)null;
    var isHandler = components.Any(c => PointerHandlers.Contains(c.ScriptType.Replace("SkillsArena.", "")));
    var background = (Type: "", Properties: "");

    if (image != null) {
      var graphic = Image(image.Body);
      if (button != null) {
        background = (graphic.Type, "show_behind_parent = true\nlayout_mode = 1\nanchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\nmouse_filter = 2\n" + Script(graphic.Script) + graphic.Properties);
      } else {
        type = graphic.Type;
        builtInScript = graphic.Script;
        properties.Append(graphic.Properties);
        if (image.Body.Text("m_Enabled") != "1") {
          properties.Append("visible = false\n");
        }
      }
    }
    if (Find("UnityEngine.UI.RectMask2D") != null) {
      properties.Append("clip_contents = true\n");
    }
    if (rawImage != null) {
      type = "TextureRect";
      properties.Append(UnityProject.IsNull(rawImage.Body.Map("m_Texture")) ? "" : $"texture = {Texture(rawImage.Body.Map("m_Texture"))}\n");
      properties.Append("expand_mode = 1\n");
    }
    if (row != null) {
      type = "HBoxContainer";
      var isCentered = int.Parse(row.Body.Text("m_ChildAlignment"), CultureInfo.InvariantCulture) % 3 == 1;
      properties.Append($"grow_horizontal = {(isCentered ? 2 : 1)}\ntheme_override_constants/separation = {row.Body.Text("m_Spacing")}\n" + (isCentered ? "alignment = 1\n" : ""));
    }
    var values = (Text: "", Color: "");
    if (text != null) {
      type = "Label";
      properties.Append(Label(text.Body, out values));
    }
    if (button != null) {
      type = "Button";
      var target = button.Body.Map("m_TargetGraphic");
      switch (button.Body.Text("m_Transition")) {
        case "0":
          break;
        case "1":
          builtInScript = "res://Common/UIButton.cs";
          var colors = button.Body.Map("m_Colors");
          foreach (var color in new[] { "Normal", "Highlighted", "Pressed", "Disabled" }) {
            properties.Append($"{color}Color = {Color(colors.Map($"m_{color}Color"))}\n");
          }
          break;
        case "2":
          builtInScript = Scripts + "UISpriteButton.cs";
          var sprites = button.Body.Map("m_SpriteState");
          properties.Append($"Highlighted = {Texture(sprites.Map("m_HighlightedSprite"))}\nPressedDown = {Texture(sprites.Map("m_PressedSprite"))}\n");
          break;
      }
      if (builtInScript != null) {
        nodePaths.Add("Target");
        properties.Append($"Target = NodePath(\"{(image != null ? "Background" : Relative(path, NodeOf(target.Text("fileID"))))}\")\n");
      }
    }
    var takesMouse = !inHandler && (isHandler || button != null || (image != null && image.Body.Text("m_RaycastTarget") == "1"));
    properties.Append($"mouse_filter = {(takesMouse ? 0 : 2)}\n");

    var scriptPath = builtInScript;
    if (ObjectOf(transform).Body.Text("m_Name") == "TouchControls") {
      // The on-screen stick and button of Unity's input system, and UITouchLook.
      scriptPath = Scripts + "UITouchControls.cs";
      foreach (var part in new[] { "LookArea", "MoveStick", "JumpButton" }) {
        nodePaths.Add(part);
        properties.Append($"{part} = NodePath(\"{part}\")\n");
      }
      nodePaths.Add("Knob");
      properties.Append("Knob = NodePath(\"MoveStick/Knob\")\n");
    } else if (scriptName != null && scriptName != "UITouchLook") {
      scriptPath = Scripts + scriptName + ".cs";
      nodePaths.AddRange(Fields(scriptName, script.Body, path, properties));
      if (scriptName == "MenuCharacter") {
        properties.Append($"Prototype = {script.Body.Map("Prototype").Map("Id").Text("Value")}\n");
      }
    } else if (name == "Avatars") {
      scriptPath = Scripts + "MenuCharacters.cs";
    }
    _scene.Node(name, type, parent, Script(scriptPath) + properties + extra, null, nodePaths.ToArray());

    var self = parent == null ? "." : SceneText.Child(parent, name);
    if (background.Type.Length > 0) {
      _scene.Node("Background", background.Type, self, background.Properties);
    }
    if (tooltip != null) {
      var fields = new StringBuilder();
      Fields("UITooltipTrigger", tooltip.Body, path, fields);
      _scene.Node("Tooltip", "Node", self, Script(Scripts + "UITooltipTrigger.cs") + fields);
    }
    if (values.Text.Length > 0) {
      _scene.Node("Values", "Label", self, "layout_mode = 1\nanchors_preset = -1\nanchor_left = 0.44\nanchor_right = 1.0\nanchor_bottom = 1.0\nmouse_filter = 2\n"
        + $"{LabelFont(text.Body)}theme_override_colors/font_color = {values.Color}\ntext = {Quoted(values.Text)}\n");
    }
    foreach (var child in Children(transform)) {
      var childName = child.Stripped ? InstanceName(child) : ObjectOf(child).Body.Text("m_Name");
      if (childName == "MenuButton") {
        continue;   // the corner button of the menu
      }
      Node(child, childName, self, Join(path, childName), inHandler: inHandler || isHandler);
    }
  }

  string Script(string path) => path == null ? "" : $"script = {_scene.External("Script", path)}\n";

  (string Type, string Script, string Properties) Image(YamlMap image) {
    var color = image.Map("m_Color");
    var sprite = image.Map("m_Sprite");
    if (UnityProject.IsNull(sprite)) {
      return ("ColorRect", null, $"color = {Color(color)}\n");
    }
    var tint = IsWhite(color) ? "" : $"self_modulate = {Color(color)}\n";
    var path = _project.PathOf(sprite);
    switch (image.Text("m_Type")) {
      case "3":
        if (image.Text("m_FillMethod") != "4" || image.Text("m_FillOrigin") != "2" || image.Text("m_FillClockwise") != "0" || !path.EndsWith("WhiteSquare.png", StringComparison.Ordinal)) {
          throw Error("only a plain radial fill from the top, counterclockwise, is converted");
        }
        return ("Control", Scripts + "UIRadialFill.cs", tint);
      case "1":
        var meta = File.ReadAllText(Path.Combine(_project.Root, path + ".meta"));
        var border = Regex.Match(meta, @"spriteBorder: \{x: (\S+), y: (\S+), z: (\S+), w: (\S+)\}").Groups;
        var density = float.Parse(Regex.Match(meta, @"spritePixelsToUnits: (\S+)").Groups[1].Value, CultureInfo.InvariantCulture);
        var scale = ReferencePixelsPerUnit / density / Number(image, "m_PixelsPerUnitMultiplier");
        // Unity: left, bottom, right, top.
        return ("Control", Scripts + "UISliced.cs", $"{tint}Texture = {Texture(sprite)}\nBorder = Vector4({border[1].Value}, {border[4].Value}, {border[3].Value}, {border[2].Value})\nBorderScale = {Text(scale)}\n");
      case "0":
        return ("TextureRect", null, $"{tint}texture = {Texture(sprite)}\nexpand_mode = 1\n" + (image.Text("m_PreserveAspect") == "1" ? "stretch_mode = 5\n" : ""));
      default:
        throw Error($"an image of type {image.Text("m_Type")}");
    }
  }

  string Font => _scene.External("FontFile", "res://Platformer/3rdParty/Starter-Kit-3D-Platformer/fonts/lilita_one_regular.ttf");

  string LabelFont(YamlMap text) {
    var properties = new StringBuilder();
    var size = Number(text, "m_fontSize");
    if (text.Text("m_fontStyle") == "2") {
      _italicFont ??= _scene.Internal("FontVariation", $"base_font = {Font}\nvariation_transform = Transform2D(1, 0.2, 0, 1, 0, 0)\n");
      properties.Append($"theme_override_fonts/font = {_italicFont}\n");
    } else if (Number(text, "m_characterSpacing") != 0) {
      _spacedFont ??= _scene.Internal("FontVariation", $"base_font = {Font}\nspacing_glyph = 1\n");
      properties.Append($"theme_override_fonts/font = {_spacedFont}\n");
    }
    var material = _project.PathOf(text.Map("m_sharedMaterial"));
    if (material.EndsWith(".mat", StringComparison.Ordinal)) {
      var saved = Material(material);
      float Value(string name) => Number(Saved(saved, "m_Floats", name), name);
      // How far the outline reaches out of the glyph: TextMesh Pro's shader, in texels of its atlas.
      var texels = (Value("_FaceDilate") + Value("_OutlineWidth")) * Value("_ScaleRatioA") * Value("_GradientScale");
      var outline = Math.Max(1, (int)MathF.Round(texels / FontSamplingSize * size * OutlineSizePerWidth));
      properties.Append($"theme_override_colors/font_outline_color = {Color(MaterialColor(material))}\ntheme_override_constants/outline_size = {outline}\n");
    }
    return properties.Append($"theme_override_constants/line_spacing = 0\ntheme_override_font_sizes/font_size = {Text(MathF.Round(size))}\n").ToString();
  }

  string Label(YamlMap text, out (string Text, string Color) values) {
    values = ("", "");
    var content = text.Text("m_text") ?? "";
    var table = Regex.Matches(content, @"^(.*?)<pos=44%><color=(#\w+)>(.*?)</color>$", RegexOptions.Multiline);
    if (table.Count > 0) {
      // Two columns: Godot's labels have no tags.
      values = (string.Join('\n', table.Select(m => m.Groups[3].Value)), HexColor(table[0].Groups[2].Value));
      content = string.Join('\n', table.Select(m => m.Groups[1].Value));
    }
    if (content.Contains('<')) {
      throw Error($"a text with tags: {content}");
    }
    var horizontal = text.Text("m_HorizontalAlignment") switch { "1" => 0, "2" => 1, "4" => 2, var other => throw Error($"horizontal alignment {other}") };
    var vertical = text.Text("m_VerticalAlignment") switch { "256" => 0, "512" or "4096" => 1, "1024" => 2, var other => throw Error($"vertical alignment {other}") };
    var isWrapped = text.Text("m_TextWrappingMode") == "1" && vertical == 0;
    // A text that is larger than its rectangle grows away from the side it is aligned to.
    string Grow(int alignment) => alignment switch { 0 => "1", 1 => "2", _ => "0" };
    return $"grow_horizontal = {Grow(horizontal)}\ngrow_vertical = {Grow(vertical)}\n{LabelFont(text)}theme_override_colors/font_color = {Color(text.Map("m_fontColor"))}\n"
      + $"text = {Quoted(content)}\nhorizontal_alignment = {horizontal}\nvertical_alignment = {vertical}\n" + (isWrapped ? "autowrap_mode = 3\n" : "");
  }

  // Canvases

  void ScreenCanvas(UnityDocument root, string name) {
    var script = ComponentsOf(root).Single(c => c.ScriptType == "SkillsArena." + name);
    var fields = new StringBuilder();
    if (name == "GameUI") {
      var blur = _documents.Single(d => d.ScriptType == "UnityEngine.Rendering.Volume");
      _nodePaths[ObjectOf(blur).FileId] = "Blur/Rect";
    }
    var nodePaths = Fields(name, script.Body, "", fields);
    if (name == "GameUI") {
      nodePaths.Add("MenuBlur");
      fields.Append("MenuBlur = NodePath(\"MenuBlur/Rect\")\n");
    }
    // The tooltip is above the menu.
    _scene.Node(name, "CanvasLayer", null, $"layer = {(name == "UITooltip" ? 100 : 0)}\n{Script(Scripts + name + ".cs")}{fields}", null, nodePaths.ToArray());
    if (name == "GameUI") {
      Blur("Blur", "Settings/URP/VolumeProfile_SkillsManagement.asset");
      Blur("MenuBlur", "Settings/URP/VolumeProfile_Menu.asset");
    }
    _scene.Node("Canvas", "Control", ".", $"layout_mode = 3\nanchors_preset = 0\nmouse_filter = 2\ntheme = {_scene.External("Theme", Theme)}\n{Script("res://Common/UICanvas.cs")}");
    foreach (var child in Children(root).Where(c => c.Stripped || c.TypeName == "RectTransform")) {
      var childName = child.Stripped ? InstanceName(child) : ObjectOf(child).Body.Text("m_Name");
      Node(child, childName, "Canvas", "Canvas/" + childName);
    }
    if (name == "GameUI") {
      _scene.Node("UITooltip", null, ".", "", _scene.External("PackedScene", _project.GodotPath("Prefabs/UI/UITooltip.prefab")));   // in Unity a part of the menu
    }
  }

  /// <summary>A volume with a depth of field that blurs everything, and a color adjustment.</summary>
  void Blur(string name, string profile) {
    var adjustments = _project.Documents(profile).Single(d => d.Body.Text("m_Name") == "ColorAdjustments").Body;
    _scene.Node(name, "CanvasLayer", ".", "layer = -1\n");
    _scene.Node("Rect", "ColorRect", name, "visible = false\nanchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\nmouse_filter = 2\n"
      + $"{Script(Scripts + "UIBlur.cs")}Shader = {_scene.External("Shader", "res://Arena/Shaders/UI/UI-Blur.gdshader")}\n"
      + $"Exposure = {adjustments.Map("postExposure").Text("m_Value")}\nSaturation = {Text(Number(adjustments.Map("saturation"), "m_Value") / 100)}\n");
  }

  // Around the canvas there is room for the floating texts and the auras.
  const int ViewWidth = 480, ViewHeight = 300, ViewBottom = 20, ViewResolution = 2;

  /// <summary>The canvas over an entity: a viewport with the UI, on a quad that turns to the camera.</summary>
  void WorldCanvas(UnityDocument root) {
    var canvas = Children(root).Single();
    Paths(canvas, "Viewport/Canvas", "");
    var body = canvas.Body;
    var scale = Number(body.Map("m_LocalScale"), "x");
    var size = body.Map("m_SizeDelta");
    float width = Number(size, "x"), height = Number(size, "y");
    var script = ComponentsOf(root).Single(c => c.ScriptType == "SkillsArena.EntityUI");
    var fields = new StringBuilder();
    var nodePaths = Fields("EntityUI", script.Body, "", fields);
    nodePaths.AddRange(new[] { "Quad", "Viewport" });
    fields.Append("Quad = NodePath(\"Quad\")\nViewport = NodePath(\"Viewport\")\n");
    _scene.Node("EntityUI", "Node3D", null, $"{Script(Scripts + "EntityUI.cs")}{fields}Height = {body.Map("m_AnchoredPosition").Text("y")}\n", null, nodePaths.ToArray());
    var mesh = _scene.Internal("QuadMesh", $"size = Vector2({Text(ViewWidth * scale)}, {Text(ViewHeight * scale)})\ncenter_offset = Vector3(0, {Text((ViewHeight / 2f - ViewBottom) * scale)}, 0)\n");
    var material = _scene.Internal("ShaderMaterial", $"resource_local_to_scene = true\nrender_priority = 10\nshader = {_scene.External("Shader", "res://Arena/Shaders/UI/UI-World.gdshader")}\n");
    _scene.Node("Quad", "MeshInstance3D", ".", $"top_level = true\nmaterial_override = {material}\ncast_shadow = 0\nmesh = {mesh}\n");
    _scene.Node("Viewport", "SubViewport", ".", $"disable_3d = true\ntransparent_bg = true\nhandle_input_locally = false\ngui_disable_input = true\n"
      + $"size = Vector2i({ViewWidth * ViewResolution}, {ViewHeight * ViewResolution})\nsize_2d_override = Vector2i({ViewWidth}, {ViewHeight})\nsize_2d_override_stretch = true\nrender_target_update_mode = 0\n");
    var left = (ViewWidth - width) / 2;
    var bottom = ViewHeight - ViewBottom;
    _scene.Node("Canvas", "Control", "Viewport", $"layout_mode = 3\nanchors_preset = 0\noffset_left = {Text(left)}\noffset_top = {Text(bottom - height)}\noffset_right = {Text(left + width)}\noffset_bottom = {bottom}\n"
      + $"mouse_filter = 2\ntheme = {_scene.External("Theme", Theme)}\n");
    foreach (var child in Children(canvas)) {
      var name = ObjectOf(child).Body.Text("m_Name");
      Node(child, name, "Viewport/Canvas", "Viewport/Canvas/" + name, inHandler: true);
    }
  }
}
