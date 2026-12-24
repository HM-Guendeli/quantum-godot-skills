namespace Unity2Godot;

using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// A Unity scene as a Godot level: the prefabs it places become scenes of their own (model, static colliders), and the
/// scene's objects become nodes with the same names, parents and transforms. What has no counterpart in the scene file,
/// or none in Godot (menu, camera, sky, session), comes from <see cref="Level"/>'s fixed part.
/// </summary>
sealed class LevelScene {
  /// <summary>Unity's importer mirrors a model on its x axis and Godot's does not. The colliders have Unity's numbers, so the model gets mirrored.</summary>
  static readonly Pose Mirrored = Pose.Identity with { Scale = new Vector3(-1, 1, 1) };

  sealed class Instance {
    public string Prefab;
    public string Name;
    public string Parent;   // the parent Transform's file ID
    public Pose Pose;
    public readonly List<(string Target, string Path, string Value)> Overrides = new();   // other than name and transform
  }

  readonly UnityProject _project;
  readonly string _path;
  readonly List<UnityDocument> _documents;
  readonly Dictionary<string, UnityDocument> _byId;
  readonly Dictionary<string, Instance> _instances = new(StringComparer.Ordinal);
  readonly UnityMap _map;

  public LevelScene(UnityProject project, string path, string map) {
    _project = project;
    _path = path;
    _documents = project.Documents(path);
    _byId = _documents.ToDictionary(d => d.FileId);
    _map = new UnityMap(project, map);
    foreach (var document in _documents.Where(d => d.TypeName == "PrefabInstance")) {
      _instances.Add(document.FileId, ReadInstance(document.Body));
    }
  }

  Exception Error(string message) => new InvalidDataException($"{_path}: {message}");

  Instance ReadInstance(YamlMap body) {
    var modification = body.Map("m_Modification");
    foreach (var key in new[] { "m_RemovedComponents", "m_RemovedGameObjects", "m_AddedGameObjects", "m_AddedComponents" }) {
      if (modification.List(key) is { Count: > 0 }) {
        throw Error($"a prefab instance with {key}");
      }
    }
    var instance = new Instance { Prefab = _project.PathOf(body.Map("m_SourcePrefab")), Parent = modification.Map("m_TransformParent").Text("fileID") };
    var transform = new YamlMap {
      ["m_LocalPosition"] = new YamlMap { ["x"] = "0", ["y"] = "0", ["z"] = "0" },
      ["m_LocalRotation"] = new YamlMap { ["x"] = "0", ["y"] = "0", ["z"] = "0", ["w"] = "1" },
      ["m_LocalScale"] = new YamlMap { ["x"] = "1", ["y"] = "1", ["z"] = "1" },
    };
    string root = null;
    foreach (YamlMap change in modification.List("m_Modifications")) {
      var path = change.Text("propertyPath");
      var target = change.Map("target").Text("fileID");
      var value = change.Text("value");
      if (path == "m_Name") {
        instance.Name = value;
      } else if (Regex.Match(path, @"^(m_Local(?:Position|Rotation|Scale))\.([xyzw])$") is { Success: true } match) {
        if ((root ??= target) != target) {
          throw Error($"{instance.Prefab}: a moved child");
        }
        transform.Map(match.Groups[1].Value)[match.Groups[2].Value] = value;
      } else if (!path.StartsWith("m_LocalEulerAnglesHint", StringComparison.Ordinal)) {
        instance.Overrides.Add((target, path, value));
      }
    }
    instance.Pose = Pose.Read(transform);
    instance.Name ??= Path.GetFileNameWithoutExtension(instance.Prefab);
    return instance;
  }

  bool IsModel(Instance instance) => instance.Prefab.StartsWith("3rdParty/", StringComparison.Ordinal);
  bool IsEntity(Instance instance) => _project.Documents(instance.Prefab).Any(d => d.ScriptType == "Quantum.QuantumEntityPrototype");

  public IEnumerable<string> ModelPrefabs => _instances.Values.Where(IsModel).Select(i => i.Prefab).Distinct().Order(StringComparer.Ordinal);

  Pose World(string transformId) =>
    transformId == "0" ? Pose.Identity : World(_byId[transformId].Body.Map("m_Father").Text("fileID")) * Pose.Read(_byId[transformId].Body);

  Pose World(Instance instance) => World(instance.Parent) * instance.Pose;

  /// <summary>The path of the FBX that <paramref name="prefab"/> wraps.</summary>
  public string ModelOf(string prefab) => _project.PathOf(_project.Documents(prefab).Single(d => d.TypeName == "PrefabInstance").Body.Map("m_SourcePrefab"));

  /// <summary>A model prefab: its FBX, and a static body with the colliders that have a Quantum collider (the rest, Unity's floor tiles, are Unity physics only).</summary>
  public string ConvertPrefab(string prefab) {
    var name = Path.GetFileNameWithoutExtension(prefab);
    var documents = _project.Documents(prefab);
    var modifications = documents.Single(d => d.TypeName == "PrefabInstance").Body.Map("m_Modification").List("m_Modifications").Cast<YamlMap>().ToList();
    var rootObject = modifications.Single(m => m.Text("propertyPath") == "m_Name").Map("target").Text("fileID");
    foreach (var change in modifications.Where(m => m.Text("propertyPath").StartsWith("m_Local", StringComparison.Ordinal))) {
      var isUnit = change.Text("propertyPath") is "m_LocalRotation.w" || change.Text("propertyPath").StartsWith("m_LocalScale", StringComparison.Ordinal);
      if (float.Parse(change.Text("value"), CultureInfo.InvariantCulture) != (isUnit ? 1 : 0)) {
        throw new InvalidDataException($"{prefab}: the model is moved inside the prefab");
      }
    }

    var scene = new SceneText();
    var colliders = documents.Where(d => d.ScriptType.StartsWith("Quantum.QuantumStatic", StringComparison.Ordinal)).ToList();
    var model = scene.External("PackedScene", _project.GodotPath(ModelOf(prefab)));
    scene.Node(name, colliders.Count > 0 ? "StaticBody3D" : "Node3D", null);
    scene.Node("Model", null, ".", SceneText.Transform(Mirrored), model);
    foreach (var collider in colliders) {
      var gameObject = documents.Single(d => d.FileId == collider.Body.Map("m_GameObject").Text("fileID"));
      var isRoot = gameObject.Body.Map("m_CorrespondingSourceObject").Text("fileID") == rootObject;
      var instance = _instances.Values.First(i => i.Prefab == prefab);
      var shapeName = "Shape";
      var pose = Pose.Identity;
      if (!isRoot) {
        // A node inside the FBX: Unity's map has its place in the world.
        var extents = UnityMap.Vector(collider.Body.Map("Size")) / 2;
        var names = _instances.Values.Select(i => i.Name).ToHashSet();
        var baked = _map.Colliders.Single(c => !names.Contains(c.Name) && Vector3.Distance(c.BoxExtents, extents) < 1e-4f);
        var world = World(instance);
        var offset = UnityMap.Vector(collider.Body.Map("PositionOffset"));
        var rotation = Quaternion.Normalize(Quaternion.Conjugate(world.Rotation) * baked.Pose.Rotation);
        pose = new Pose(world.InversePoint(baked.Pose.Position) - Vector3.Transform(offset, rotation), rotation, Vector3.One);
        shapeName = "Shape_" + baked.Name;
      }
      Vector3[] faces = null;
      if (collider.ScriptType == "Quantum.QuantumStaticMeshCollider3D") {
        var world = World(instance);
        faces = _map.Colliders.Single(c => c.Name == instance.Name && c.Triangles != null).Triangles.Select(world.InversePoint).ToArray();
      }
      Shape(scene, ".", shapeName, collider, pose, faces);
    }
    return scene.ToString();
  }

  /// <summary>A Quantum static collider component as a <c>CollisionShape3D</c> of a static body.</summary>
  void Shape(SceneText scene, string parent, string name, UnityDocument collider, Pose pose, Vector3[] faces) {
    var body = collider.Body;
    var settings = body.Map("Settings");
    if (settings.Text("Trigger") != "0" || settings.Text("MutableMode") != "0"
        || settings.Map("PhysicsMaterial").Map("Id").Text("Value") != "0" || settings.Map("UserAsset").Map("Id").Text("Value") != "0") {
      throw Error($"{collider.ScriptType} {collider.FileId}: these settings are not converted");
    }
    string shape;
    if (faces != null) {
      if (body.Text("SmoothSphereMeshCollisions") != "0") {
        throw Error($"{collider.ScriptType} {collider.FileId}: smooth sphere collisions are not converted");
      }
      var numbers = string.Join(", ", faces.Select(v => $"{SceneText.Number(v.X)}, {SceneText.Number(v.Y)}, {SceneText.Number(v.Z)}"));
      shape = scene.Internal("ConcavePolygonShape3D", $"data = PackedVector3Array({numbers})\n");
    } else {
      if (UnityMap.Vector(body.Map("RotationOffset")) != Vector3.Zero) {
        throw Error($"{collider.ScriptType} {collider.FileId}: a rotated shape");
      }
      pose *= Pose.Identity with { Position = UnityMap.Vector(body.Map("PositionOffset")) };
      shape = collider.ScriptType switch {
        "Quantum.QuantumStaticBoxCollider3D" => scene.Internal("BoxShape3D", $"size = {SceneText.Vector(UnityMap.Vector(body.Map("Size")))}\n"),
        "Quantum.QuantumStaticCapsuleCollider3D" => scene.Internal("CapsuleShape3D",
          $"radius = {SceneText.Number(UnityMap.Fp(body, "Radius"))}\nheight = {SceneText.Number(UnityMap.Fp(body, "Height"))}\n"),
        _ => throw Error($"{collider.ScriptType} is not converted"),
      };
    }
    scene.Node(name, "CollisionShape3D", parent, SceneText.Transform(pose) + $"shape = {shape}\n");
  }

  public string Convert() {
    var scene = new SceneText();
    scene.Node(Path.GetFileNameWithoutExtension(_path), "Node3D", null);
    var light = _documents.Single(d => d.TypeName == "Light").Body;
    new Level(_map).Begin(scene, light, World(TransformOf(light.Map("m_GameObject").Text("fileID")).FileId));
    foreach (var root in new[] { "Dungeon", "SpawnPoints", "Entities" }) {
      var transform = _documents.Single(d => d.TypeName == "Transform" && !d.Stripped && NameOf(d) == root && d.Body.Map("m_Father").Text("fileID") == "0");
      Tree(scene, transform, ".");
    }
    Level.End(scene);
    return scene.ToString();
  }

  UnityDocument TransformOf(string gameObject) => _documents.Single(d => d.TypeName == "Transform" && d.Body.Map("m_GameObject")?.Text("fileID") == gameObject);
  string NameOf(UnityDocument component) => _byId[component.Body.Map("m_GameObject").Text("fileID")].Body.Text("m_Name");

  void Tree(SceneText scene, UnityDocument transform, string parent) {
    if (transform.Stripped) {
      Place(scene, _instances[transform.Body.Map("m_PrefabInstance").Text("fileID")], parent);
      return;
    }
    var gameObjectId = transform.Body.Map("m_GameObject").Text("fileID");
    var gameObject = _byId[gameObjectId].Body;
    var name = gameObject.Text("m_Name");
    var components = _documents.Where(d => d.TypeName is not ("GameObject" or "Transform") && d.Body.Map("m_GameObject")?.Text("fileID") == gameObjectId).ToList();
    var colliders = components.Where(d => d.ScriptType.StartsWith("Quantum.QuantumStatic", StringComparison.Ordinal)).ToList();
    if (components.Except(colliders).Any(d => d.TypeName != "BoxCollider")) {
      throw Error($"{name} has components that are not converted");
    }
    var layer = int.Parse(gameObject.Text("m_Layer"), CultureInfo.InvariantCulture);
    scene.Node(name, colliders.Count > 0 ? "StaticBody3D" : "Node3D", parent,
      SceneText.Transform(Pose.Read(transform.Body)) + (colliders.Count > 0 && layer != 0 ? $"collision_layer = {1u << layer}\n" : ""));
    var path = SceneText.Child(parent, name);
    foreach (var collider in colliders) {
      Shape(scene, path, "Shape", collider, Pose.Identity, null);
    }
    foreach (YamlMap child in transform.Body.List("m_Children") ?? new List<object>()) {
      Tree(scene, _byId[child.Text("fileID")], path);
    }
  }

  void Place(SceneText scene, Instance instance, string parent) {
    if (!IsModel(instance) && !IsEntity(instance)) {
      throw Error($"{instance.Prefab} is not converted");
    }
    scene.Node(instance.Name, null, parent, SceneText.Transform(instance.Pose), scene.External("PackedScene", _project.GodotPath(instance.Prefab)));
    if (instance.Overrides.Count == 0) {
      return;
    }
    // Component values changed in the level: its own copy of the prefab's component list.
    var documents = UnityYaml.Load(Path.Combine(_project.Root, instance.Prefab));
    foreach (var (target, path, value) in instance.Overrides) {
      var map = documents.Single(d => d.FileId == target).Body;
      var keys = path.Split('.');
      foreach (var key in keys[..^1]) {
        map = map.Map(key) ?? throw Error($"{instance.Prefab} has no {path}");
      }
      if (!map.Has(keys[^1])) {
        throw Error($"{instance.Prefab} has no {path}");
      }
      map[keys[^1]] = value;
    }
    var script = scene.External("Script", "res://addons/quantum/Runtime/Authoring/QuantumComponentList.cs");
    var components = scene.Internal("Resource", $"script = {script}\n{EntityScene.Components(_project, instance.Prefab, documents)}");
    var node = SceneText.Child(parent, instance.Name);
    scene.Node("Prototype", null, node, $"Components = {components}\n");
    scene.Editable(node);
  }
}

/// <summary>The part of the Arena level that is written for Godot, from the starter's levels.</summary>
sealed class Level {
  readonly UnityMap _map;

  public Level(UnityMap map) => _map = map;

  public void Begin(SceneText scene, YamlMap light, Pose lightPose) {
    var sky = scene.Internal("Sky", $"sky_material = {scene.External("Material", "res://Arena/Materials/Sky.tres")}\n");
    // Ambient: Unity's gradient (sky, equator, ground) has no counterpart; this is the middle of its sky and equator.
    // Glow: Unity's Bloom has threshold 0.75, intensity 1.5 and scatter 0.25.
    var environment = scene.Internal("Environment", $"background_mode = 2\nsky = {sky}\n"
      + "ambient_light_source = 2\nambient_light_color = Color(0.668, 0.781, 0.946, 1)\nreflected_light_source = 2\n"
      + "glow_enabled = true\nglow_intensity = 0.6\nglow_blend_mode = 0\nglow_hdr_threshold = 1.0\n");
    scene.Node("Environment", "WorldEnvironment", ".", $"environment = {environment}\n");
    var color = light.Map("m_Color");
    // Unity's lights shine along +Z, Godot's along -Z.
    var pose = lightPose with { Rotation = lightPose.Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI) };
    scene.Node("DirectionalLight", "DirectionalLight3D", ".", SceneText.Transform(pose)
      + $"light_color = Color({color.Text("r")}, {color.Text("g")}, {color.Text("b")}, 1)\nlight_energy = {light.Text("m_Intensity")}.0\n"
      + "shadow_enabled = true\ndirectional_shadow_max_distance = 50.0\n");
    scene.Node("Map", "Node", ".", $"script = {scene.External("Script", "res://addons/quantum/Runtime/Authoring/QuantumMap.cs")}\n"
      + $"MapGuid = {_map.MapGuid}\nMeshDataGuid = {_map.MeshDataGuid}\n");
  }

  public static void End(SceneText scene) {
    var starter = scene.External("Script", "res://addons/quantum/Runtime/QuantumSessionStarter.cs");
    var server = scene.External("Resource", "res://QuantumUser/Resources/QuantumServerSettings.tres");
    var config = scene.External("Resource", "res://Arena/Settings/ArenaSessionConfig.tres");
    scene.Raw("\n[node name=\"SessionStarter\" type=\"Node\" parent=\".\" node_paths=PackedStringArray(\"Map\")]\n"
      + $"script = {starter}\nMap = NodePath(\"../Map\")\nServerSettings = {server}\nSessionConfig = {config}\n"
      + "RuntimeConfig/SimulationConfig = 307880031874497647\nRuntimeConfig/SystemsConfig = 514732290004600427\n"
      + "RuntimeConfig/DefaultPlayerAvatar = 1420444199255397864\n"
      + "Players/count = 1\nPlayers/0/PlayerAvatar = 1420444199255397864\nPlayers/0/PlayerNickname = \"\"\n");
    scene.Node("Views", "Node", ".", $"script = {scene.External("Script", "res://addons/quantum/Runtime/Views/EntityViewManager.cs")}\n");
    var zone = scene.External("Script", "res://Arena/Scripts/View/UI/SkillsManagementZone.cs");
    var font = scene.External("FontFile", "res://Platformer/3rdParty/Starter-Kit-3D-Platformer/fonts/lilita_one_regular.ttf");
    scene.Raw($"""

      [node name="SkillsManagementZone" type="Node3D" parent="." node_paths=PackedStringArray("Label")]
      transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, -8, 0, -8)
      script = {zone}
      Label = NodePath("Label")

      [node name="Label" type="Label3D" parent="SkillsManagementZone"]
      transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 2, 0)
      pixel_size = 0.005
      billboard = 1
      modulate = Color(1, 0.84, 0.3, 1)
      outline_size = 0
      text = "Skills Management"
      font = {font}
      font_size = 80

      """);
    scene.Node("ArenaPlayer", null, ".", "", scene.External("PackedScene", "res://Arena/Prefabs/ArenaPlayer.tscn"));
    var menu = scene.External("PackedScene", "res://Common/GameMenu.tscn");
    scene.Raw($"\n[node name=\"GameMenu\" parent=\".\" node_paths=PackedStringArray(\"Starter\") instance={menu}]\n"
      + "GameModeIdentifier = \"SkillsArena\"\nStarter = NodePath(\"../SessionStarter\")\n");
    scene.Node("SampleName", null, "GameMenu/Canvas/Panel/Header", "text = \"SKILLS ARENA\"\n");
    scene.Node("Header", null, "GameMenu/Canvas/Panel", $"self_modulate = {Accent}\n");
    scene.Node("Overlay", null, "GameMenu/Canvas/Panel/Logo", "self_modulate = Color(1, 0.7, 0.4, 1)\n");
    foreach (var button in new[] { "PlayOnline", "PlayOffline" }) {
      scene.Node(button, null, "GameMenu/Canvas/Panel/Start",
        $"NormalColor = {Accent}\nHighlightedColor = Color(0.88, 0.44, 0.1, 1)\nPressedColor = Color(0.62, 0.29, 0.03, 1)\n");
    }
    var characters = scene.External("PackedScene", "res://Arena/Prefabs/UI/MenuCharacters.tscn");
    var menuIcon = scene.External("Texture2D", "res://Arena/Textures/UI/SettingMenu.png");
    scene.Raw($"""

      [node name="Characters" parent="GameMenu/Canvas/Panel" instance={characters}]
      anchor_top = 0.0
      anchor_bottom = 0.0
      offset_left = -150.0
      offset_top = 180.0
      offset_right = -50.0
      offset_bottom = 280.0

      [node name="MenuButton" parent="GameMenu/Canvas" node_paths=PackedStringArray("Target")]
      anchor_left = 1.0
      anchor_right = 1.0
      offset_left = -56.0
      offset_top = 22.0
      offset_right = -22.0
      offset_bottom = 56.0
      Target = NodePath("Icon")
      HighlightedColor = Color(1.25, 1.25, 1.25, 1)
      PressedColor = Color(0.8, 0.8, 0.8, 1)

      [node name="Background" parent="GameMenu/Canvas/MenuButton"]
      visible = false

      [node name="Icon" parent="GameMenu/Canvas/MenuButton"]
      self_modulate = Color(0.9137255, 0.8745098, 0.78039217, 1)
      texture = {menuIcon}

      """);
    scene.Editable("GameMenu");
  }

  const string Accent = "Color(0.75, 0.35, 0.05, 1)";
}
