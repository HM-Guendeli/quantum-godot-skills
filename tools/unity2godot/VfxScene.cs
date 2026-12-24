namespace Unity2Godot;

using System.Globalization;
using System.Text;

/// <summary>What the scenes use, converted when they are: Unity paths.</summary>
sealed class VfxResources {
  public readonly SortedSet<string> Materials = new(StringComparer.Ordinal);
  public readonly SortedSet<string> Meshes = new(StringComparer.Ordinal);
  /// <summary>Clips, and whether the component that plays them loops them.</summary>
  public readonly SortedDictionary<string, bool> Clips = new(StringComparer.Ordinal);
}

/// <summary>
/// The objects of an effect prefab as nodes. An object with a mesh is a <c>MeshInstance3D</c>, one with a particle system
/// a <c>VfxParticles</c>, any other a <c>Node3D</c>. Its scripts are child nodes, see <c>Arena/Scripts/View/VFX</c>.
/// Anything this does not know is an error.
/// </summary>
sealed class VfxScene {
  const string Scripts = "res://Arena/Scripts/View/VFX/";

  /// <summary>Unity's script: the node's name and class, and its properties with the names there and here.</summary>
  static readonly Dictionary<string, (string Node, string Class, (string Unity, string Godot, string Kind)[] Fields)> Behaviours = new(StringComparer.Ordinal) {
    ["DestroyAfter"] = ("DestroyAfter", "VfxDestroyAfter", [("Time", "Time", "number")]),
    ["VFXStopOnDespawn"] = ("StopOnDespawn", "VfxStopOnDespawn", []),
    ["VFXAimPoint"] = ("AimPoint", "VfxAimPoint", []),
    ["VFXGround"] = ("Ground", "VfxGround", [("Height", "Height", "number"), ("SearchAbove", "SearchAbove", "number"), ("MaxDistance", "MaxDistance", "number"), ("Follow", "Follow", "bool")]),
    ["VFXSpinner"] = ("Spinner", "VfxSpinner", [("Axis", "Axis", "vector"), ("DegreesPerSecond", "DegreesPerSecond", "number"), ("BobAmplitude", "BobAmplitude", "number"),
      ("BobFrequency", "BobFrequency", "number"), ("BobPhase", "BobPhase", "number")]),
    ["VFXCameraShake"] = ("CameraShake", "VfxCameraShake", [("Delay", "Delay", "number"), ("Strength", "Strength", "number"), ("Duration", "Duration", "number"), ("Radius", "Radius", "number")]),
    ["VFXTether"] = ("Tether", "VfxTether", [("Beam", "Beam", "node"), ("Thickness", "Thickness", "number"), ("Flow", "Flow", "node"), ("EndCap", "EndCap", "node")]),
    ["VFXNearestTarget"] = ("NearestTarget", "VfxNearestTarget", [("Radius", "Radius", "number"), ("FallbackDistance", "FallbackDistance", "number"),
      ("FallbackHeight", "FallbackHeight", "number"), ("Anchors", "Anchors", "nodes"), ("Tethers", "Tethers", "nodes")]),
    ["VFXSkinOverlay"] = ("SkinOverlay", "VfxSkinOverlay", [("Material", "Material", "material"), ("FadeIn", "FadeIn", "number"), ("FadeOut", "FadeOut", "number"), ("AttachToParent", "AttachToParent", "bool")]),
    ["VFXProjectileImpact"] = ("Impact", "VfxProjectileImpact", [("ImpactPrefab", "Impact", "scene"), ("Offset", "Offset", "vector")]),
    ["VFXProjectileTrail"] = ("Trail", "VfxProjectileTrail", [("DrainTime", "DrainTime", "number")]),
    ["VFXSpawnOnHeal"] = ("SpawnOnHeal", "VfxSpawnOnHeal", [("Prefab", "Scene", "scene")]),
  };

  readonly UnityProject _project;
  readonly SceneText _scene;
  readonly VfxResources _resources;
  readonly Dictionary<string, UnityDocument> _byId;
  readonly List<UnityDocument> _documents;
  /// <summary>The node of each object, transform and component.</summary>
  readonly Dictionary<string, string> _paths = new(StringComparer.Ordinal);

  VfxScene(UnityProject project, string prefab, SceneText scene, VfxResources resources) {
    _project = project;
    _scene = scene;
    _resources = resources;
    _documents = project.Documents(prefab);
    _byId = _documents.ToDictionary(d => d.FileId, StringComparer.Ordinal);
  }

  public static string Convert(UnityProject project, string prefab, VfxResources resources) {
    var scene = new SceneText();
    var converter = new VfxScene(project, prefab, scene, resources);
    var root = converter.Root();
    converter.Assign(root, null, Path.GetFileNameWithoutExtension(prefab));
    converter.Write(root, null, Path.GetFileNameWithoutExtension(prefab));
    return scene.ToString();
  }

  /// <summary>Adds the children and scripts of an entity prefab to the scene of the entity.</summary>
  public static void Append(UnityProject project, string prefab, SceneText scene, VfxResources resources) {
    var converter = new VfxScene(project, prefab, scene, resources);
    var root = converter.Root();
    converter.Assign(root, null, null);
    converter.Children(root, ".");
    converter.Components(root, ".");
  }

  UnityDocument Root() => _documents.Single(d => d.ClassId == 4 && !d.Stripped && UnityProject.IsNull(d.Body.Map("m_Father")));

  static string FileId(YamlMap reference) => reference.Text("fileID");

  static double Number(YamlMap map, string key) => UnityCurve.Number(map, key);
  static string Text(double value) => UnityCurve.Text(value);
  static string Vector(YamlMap v) => $"Vector3({Text(Number(v, "x"))}, {Text(Number(v, "y"))}, {Text(Number(v, "z"))})";

  UnityDocument ObjectOf(UnityDocument component) => _byId[FileId(component.Body.Map("m_GameObject"))];

  IEnumerable<UnityDocument> ComponentsOf(UnityDocument gameObject) =>
    gameObject.Body.List("m_Component").Cast<YamlMap>().Select(c => _byId[FileId(c.Map("component"))]);

  // The children of a transform, with their names made unique as Godot needs them.
  IEnumerable<(UnityDocument Transform, UnityDocument Instance, string Name)> ChildrenOf(UnityDocument transform) {
    var names = new HashSet<string>(StringComparer.Ordinal);
    foreach (YamlMap reference in transform.Body.List("m_Children") ?? []) {
      var child = _byId[FileId(reference)];
      var instance = child.Stripped ? _byId[FileId(child.Body.Map("m_PrefabInstance"))] : null;
      var name = instance != null ? Modification(instance, "m_Name") ?? Path.GetFileNameWithoutExtension(SourceOf(instance)) : ObjectOf(child).Body.Text("m_Name");
      var unique = name;
      for (var i = 2; !names.Add(unique); ++i) {
        unique = name + i;
      }
      yield return (child, instance, unique);
    }
  }

  string SourceOf(UnityDocument instance) => _project.PathOf(instance.Body.Map("m_SourcePrefab"));

  static string Modification(UnityDocument instance, string property) =>
    instance.Body.Map("m_Modification").List("m_Modifications").Cast<YamlMap>().FirstOrDefault(m => m.Text("propertyPath") == property)?.Text("value");

  // Scripts refer to objects anywhere in the prefab, so all paths are known before the first node is written.
  void Assign(UnityDocument transform, string parent, string name) {
    var path = parent == null ? "." : SceneText.Child(parent, name);
    _paths[transform.FileId] = path;
    if (transform.Stripped) {
      return;
    }
    var gameObject = ObjectOf(transform);
    _paths[gameObject.FileId] = path;
    foreach (var component in ComponentsOf(gameObject)) {
      _paths[component.FileId] = component.ClassId == 114 && Behaviours.TryGetValue(NameOf(component), out var behaviour) ? SceneText.Child(path, behaviour.Node) : path;
    }
    foreach (var (child, _, childName) in ChildrenOf(transform)) {
      Assign(child, path, childName);
    }
  }

  static string NameOf(UnityDocument script) => script.ScriptType[(script.ScriptType.LastIndexOf('.') + 1)..];

  static string RelativePath(string from, string to) {
    var a = from == "." ? [] : from.Split('/');
    var b = to == "." ? [] : to.Split('/');
    var common = 0;
    while (common < a.Length && common < b.Length && a[common] == b[common]) {
      ++common;
    }
    var parts = Enumerable.Repeat("..", a.Length - common).Concat(b[common..]).ToList();
    return parts.Count == 0 ? "." : string.Join("/", parts);
  }

  void Write(UnityDocument transform, string parent, string name) {
    var gameObject = ObjectOf(transform);
    var components = ComponentsOf(gameObject).ToList();
    var path = _paths[transform.FileId];
    var properties = new StringBuilder(gameObject.Body.Text("m_IsActive") == "0" ? "visible = false\n" : "");
    properties.Append(SceneText.Transform(Pose.Read(transform.Body)));
    var type = "Node3D";
    if (components.SingleOrDefault(c => c.ClassId == 23) is { } renderer) {
      type = "MeshInstance3D";
      properties.Append($"material_override = {Material(Materials(renderer).Single())}\n");
      properties.Append(renderer.Body.Text("m_CastShadows") == "0" ? "cast_shadow = 0\n" : "");
      properties.Append($"mesh = {Mesh(components.Single(c => c.ClassId == 33).Body.Map("m_Mesh"))}\n");
    } else if (components.SingleOrDefault(c => c.ClassId == 198) is { } system) {
      properties.Append($"script = {_scene.External("Script", Scripts + "VfxParticles.cs")}\n");
      properties.Append(Particles(system.Body, components.Single(c => c.ClassId == 199), Pose.Read(transform.Body)));
    } else if (components.FirstOrDefault(c => c.ClassId == 114 && NameOf(c) is "SkillViewObject" or "AuraViewObject") is { } view) {
      properties.Append($"script = {_scene.External("Script", $"res://addons/quantum_skills/Runtime/{NameOf(view)}Node.cs")}\n");
    }
    _scene.Node(name, type, parent, properties.ToString());
    Children(transform, path);
    Components(transform, path);
  }

  void Children(UnityDocument transform, string path) {
    foreach (var (child, instance, name) in ChildrenOf(transform)) {
      if (instance == null) {
        Write(child, path, name);
        continue;
      }
      var values = instance.Body.Map("m_Modification").List("m_Modifications").Cast<YamlMap>().Select(m => m.Text("propertyPath")).ToList();
      if (values.FirstOrDefault(v => !v.StartsWith("m_Local", StringComparison.Ordinal) && v is not ("m_Name" or "m_RootOrder")) is { } unknown) {
        throw new InvalidDataException($"the override of {unknown} in a nested prefab is not converted");
      }
      float Value(string property, float normal) => Modification(instance, property) is { } text ? float.Parse(text, CultureInfo.InvariantCulture) : normal;
      var pose = new Pose(new(Value("m_LocalPosition.x", 0), Value("m_LocalPosition.y", 0), Value("m_LocalPosition.z", 0)),
        new(Value("m_LocalRotation.x", 0), Value("m_LocalRotation.y", 0), Value("m_LocalRotation.z", 0), Value("m_LocalRotation.w", 1)),
        new(Value("m_LocalScale.x", 1), Value("m_LocalScale.y", 1), Value("m_LocalScale.z", 1)));
      _scene.Node(name, null, path, SceneText.Transform(pose), _scene.External("PackedScene", _project.GodotPath(SourceOf(instance))));
    }
  }

  void Components(UnityDocument transform, string path) {
    foreach (var component in ComponentsOf(ObjectOf(transform))) {
      switch (component.ClassId) {
        case 4 or 23 or 33 or 198 or 199:
          break;
        case 111:
          Animation(component.Body, path);
          break;
        case 114 when Behaviours.TryGetValue(NameOf(component), out var behaviour):
          Behaviour(component, path, behaviour.Node, behaviour.Class, behaviour.Fields);
          break;
        case 114 when NameOf(component) is "SkillViewObject" or "AuraViewObject" || component.ScriptType.StartsWith("Quantum.Q", StringComparison.Ordinal):
          break;
        default:
          throw new InvalidDataException($"the component {component.TypeName} {component.ScriptType} is not converted");
      }
    }
  }

  void Behaviour(UnityDocument component, string path, string node, string type, (string Unity, string Godot, string Kind)[] fields) {
    var own = SceneText.Child(path, node);
    var properties = new StringBuilder($"script = {_scene.External("Script", $"{Scripts}{type}.cs")}\n");
    var nodePaths = new List<string>();
    if (component.Body.Text("m_Enabled") != "1") {
      throw new InvalidDataException($"a disabled {type} is not converted");
    }
    foreach (var (unity, godot, kind) in fields) {
      var value = component.Body[unity] ?? throw new InvalidDataException($"{type} has no {unity}");
      string PathTo(object reference) => $"NodePath(\"{RelativePath(own, _paths[FileId((YamlMap)reference)])}\")";
      string text;
      switch (kind) {
        case "number":
          text = Text(Number(component.Body, unity));
          break;
        case "bool":
          text = (string)value == "1" ? "true" : "false";
          break;
        case "vector":
          text = Vector((YamlMap)value);
          break;
        case "nodes":
          if (value is not List<object> { Count: > 0 } references) {
            continue;
          }
          text = $"[{string.Join(", ", references.Select(PathTo))}]";
          nodePaths.Add(godot);
          break;
        default:
          if (UnityProject.IsNull((YamlMap)value)) {
            continue;
          }
          if (kind == "node") {
            nodePaths.Add(godot);
          }
          text = kind switch {
            "node" => PathTo(value),
            "material" => Material((YamlMap)value),
            _ => _scene.External("PackedScene", _project.GodotPath(_project.PathOf((YamlMap)value))),
          };
          break;
      }
      properties.Append($"{godot} = {text}\n");
    }
    _scene.Node(node, "Node", path, properties.ToString(), nodePaths: nodePaths.ToArray());
  }

  void Animation(YamlMap animation, string path) {
    if (animation.Text("m_PlayAutomatically") != "1" || animation.Text("m_WrapMode") is not ("2" or "8")) {
      throw new InvalidDataException("only an animation that plays automatically and loops or stops at its end is converted");
    }
    var clip = _project.PathOf(animation.Map("m_Animation"));
    var loops = animation.Text("m_WrapMode") == "2";
    if (_resources.Clips.TryGetValue(clip, out var other) && other != loops) {
      throw new InvalidDataException($"{clip} is played with and without a loop");
    }
    _resources.Clips[clip] = loops;
    var name = Path.GetFileNameWithoutExtension(clip);
    var library = _scene.Internal("AnimationLibrary", $"_data = {{\n&\"{name}\": {_scene.External("Animation", _project.GodotPath(clip))}\n}}\n");
    _scene.Node("Animation", "AnimationPlayer", path, $"root_node = NodePath(\"..\")\nlibraries/ = {library}\nscript = {_scene.External("Script", Scripts + "VfxAnimation.cs")}\nClip = &\"{name}\"\n");
  }

  static List<YamlMap> Materials(UnityDocument renderer) => renderer.Body.List("m_Materials").Cast<YamlMap>().ToList();

  string Material(YamlMap reference) {
    var path = _project.PathOf(reference);
    _resources.Materials.Add(path);
    return _scene.External("Material", _project.GodotPath(path));
  }

  string Mesh(YamlMap reference) {
    var path = _project.PathOf(reference);
    _resources.Meshes.Add(path);
    return _scene.External("Mesh", _project.GodotPath(path));
  }

  // Unity's module values: 0 is a constant, 3 a value between two.
  static (double Min, double Max) Range(YamlMap value) => value.Text("minMaxState") switch {
    "0" => (Number(value, "scalar"), Number(value, "scalar")),
    "3" => (Number(value, "minScalar"), Number(value, "scalar")),
    _ => throw new InvalidDataException("a start value or speed with a curve is not converted"),
  };

  static double Constant(YamlMap value) => Range(value) is var (min, max) && min == max ? max : throw new InvalidDataException("a range where only a constant is converted");

  string Curve(YamlMap value) => value.Text("minMaxState") == "1"
    ? _scene.Internal("Curve", UnityCurve.Curve(UnityCurve.Keys(value.Map("maxCurve")), Number(value, "scalar")))
    : throw new InvalidDataException("only a single curve over the lifetime is converted");

  string Particles(YamlMap system, UnityDocument rendererDocument, Pose pose) {
    var text = new StringBuilder();
    void Set(string name, string value) => text.Append($"{name} = {value}\n");
    void Value(string name, double value, double normal) {
      if (value != normal) {
        Set(name, Text(value));
      }
    }
    void Pair(string name, (double Min, double Max) range, double normal) {
      if (range != (normal, normal)) {
        Set(name, $"Vector2({Text(range.Min)}, {Text(range.Max)})");
      }
    }
    void Triple(string name, (double, double, double) v) {
      if (v != (0, 0, 0)) {
        Set(name, $"Vector3({Text(v.Item1)}, {Text(v.Item2)}, {Text(v.Item3)})");
      }
    }
    YamlMap Module(string name) => system.Map(name) is { } module && module.Text("enabled") == "1" ? module : null;
    void Expect(bool condition, string what) {
      if (!condition) {
        throw new InvalidDataException($"particle system: {what} is not converted");
      }
    }
    var known = new HashSet<string> { "InitialModule", "ShapeModule", "EmissionModule", "SizeModule", "RotationModule", "ColorModule", "VelocityModule", "NoiseModule", "ClampVelocityModule", "TrailModule" };
    foreach (var name in system.Keys.Where(k => k.EndsWith("Module", StringComparison.Ordinal) && !known.Contains(k))) {
      Expect(Module(name) == null, name);
    }
    Expect(system.Text("playOnAwake") == "1" && system.Text("prewarm") == "0" && system.Text("simulationSpeed") == "1" && system.Text("stopAction") == "0", "a main setting");
    Expect(pose.Scale.X == pose.Scale.Y && pose.Scale.X == pose.Scale.Z, "an uneven scale");

    Value("Duration", Number(system, "lengthInSec"), 1);
    if (system.Text("looping") == "1") {
      Set("Looping", "true");
    }
    Value("StartDelay", Constant(system.Map("startDelay")), 0);
    // ParticleSystemSimulationSpace: 0 Local, 1 World. The field has the name of the bool it once was.
    if (system.Text("moveWithTransform") == "0") {
      Set("WorldSpace", "false");
    } else {
      Expect(system.Text("moveWithTransform") == "1", "a custom simulation space");
    }
    Value("Scaling", Number(system, "scalingMode"), 1);

    var renderer = rendererDocument.Body;
    var mode = renderer.Text("m_RenderMode");
    var initial = system.Map("InitialModule");
    Value("MaxParticles", Number(initial, "maxNumParticles"), 200);
    Value("Gravity", Constant(initial.Map("gravityModifier")), 0);
    Pair("Lifetime", Range(initial.Map("startLifetime")), 1);
    Pair("Speed", Range(initial.Map("startSpeed")), 0);
    var size = Range(initial.Map("startSize"));
    Pair("Size", size, 1);
    if (initial.Text("size3D") == "1") {
      Expect(mode == "0", "a size per axis of anything but a billboard");
      Value("StretchY", Constant(initial.Map("startSizeY")) / Constant(initial.Map("startSize")), 1);
    }
    if (initial.Text("rotation3D") == "1") {
      var tilt = (Constant(initial.Map("startRotationX")), Constant(initial.Map("startRotationY")), Constant(initial.Map("startRotation")));
      Expect(mode == "4" || tilt is (0, 0, _), "the tilt of a billboard");
      if (mode == "4") {
        Triple("MeshTilt", tilt);
      } else {
        Pair("Rotation2D", (tilt.Item3, tilt.Item3), 0);
      }
    } else if (mode is not ("1" or "5")) {
      Pair("Rotation2D", Range(initial.Map("startRotation")), 0);
    }
    var startColor = initial.Map("startColor");
    Expect(startColor.Text("minMaxState") == "0", "a random start color");
    var color = string.Join(", ", new[] { "r", "g", "b", "a" }.Select(c => Text(Number(startColor.Map("maxColor"), c))));
    if (color != "1, 1, 1, 1") {
      Set("Color", $"Color({color})");
    }

    var emission = system.Map("EmissionModule");
    Expect(emission.Text("enabled") == "1" && Module("ShapeModule") != null, "a system without emission or shape");
    Value("RateOverTime", Constant(emission.Map("rateOverTime")), 0);
    Value("RateOverDistance", Constant(emission.Map("rateOverDistance")), 0);
    var bursts = emission.List("m_Bursts")?.Cast<YamlMap>().ToList() ?? [];
    if (bursts.Count > 0) {
      Expect(bursts.All(b => b.Text("cycleCount") == "1" && b.Text("probability") == "1"), "a repeated or random burst");
      Set("BurstTimes", $"PackedFloat32Array({string.Join(", ", bursts.Select(b => Text(Number(b, "time"))))})");
      Set("BurstCounts", $"PackedInt32Array({string.Join(", ", bursts.Select(b => Text(Constant(b.Map("countCurve")))))})");
    }

    var shape = Module("ShapeModule");
    var shapeType = shape.Text("type") switch { "0" => 0, "2" => 1, "4" => 2, "5" => 3, "10" => 4, var other => throw new InvalidDataException($"the shape {other} is not converted") };
    Value("Shape", shapeType, 0);
    Value("ShapeRadius", Number(shape.Map("radius"), "value"), 1);
    Value("ShapeThickness", Number(shape, "radiusThickness"), 1);
    if (shapeType == 2) {
      Value("ShapeAngle", Number(shape, "angle"), 25);
    }
    foreach (var (unity, godot, normal) in new[] { ("m_Position", "ShapePosition", "Vector3(0, 0, 0)"), ("m_Rotation", "ShapeRotation", "Vector3(0, 0, 0)"), ("m_Scale", "ShapeScale", "Vector3(1, 1, 1)") }) {
      if (Vector(shape.Map(unity)) != normal) {
        Set(godot, Vector(shape.Map(unity)));
      }
    }

    if (Module("VelocityModule") is { } velocity) {
      Expect(velocity.Text("inWorldSpace") == "0" && Constant(velocity.Map("speedModifier")) == 1, "a velocity in world space or with a speed modifier");
      Expect(Constant(velocity.Map("orbitalX")) == 0 && Constant(velocity.Map("orbitalZ")) == 0, "an orbit around x or z");
      var (x, y, z) = (Range(velocity.Map("x")), Range(velocity.Map("y")), Range(velocity.Map("z")));
      Triple("VelocityMin", (x.Min, y.Min, z.Min));
      Triple("VelocityMax", (x.Max, y.Max, z.Max));
      Value("OrbitalY", Constant(velocity.Map("orbitalY")), 0);
      Value("Radial", Constant(velocity.Map("radial")), 0);
    }
    if (Module("ClampVelocityModule") is { } clamp) {
      Expect(clamp.Text("dampen") == "0" && clamp.Text("multiplyDragByParticleSize") == "1" && clamp.Text("multiplyDragByParticleVelocity") == "1", "a limit of the velocity");
      Value("Drag", Constant(clamp.Map("drag")), 0);
    }
    if (Module("RotationModule") is { } rotation) {
      var isSeparate = rotation.Text("separateAxes") == "1";
      var (x, y, z) = (isSeparate ? Range(rotation.Map("x")) : (0, 0), isSeparate ? Range(rotation.Map("y")) : (0, 0), Range(rotation.Map("curve")));
      Triple("SpinMin", (x.Item1, y.Item1, z.Min));
      Triple("SpinMax", (x.Item2, y.Item2, z.Max));
    }
    if (Module("NoiseModule") is { } noise) {
      Expect(noise.Text("separateAxes") == "0" && noise.Text("damping") == "1" && noise.Text("octaves") == "1" && noise.Text("remapEnabled") == "0", "a noise setting");
      Value("NoiseStrength", Constant(noise.Map("strength")) * Constant(noise.Map("positionAmount")), 0);
      Value("NoiseFrequency", Number(noise, "frequency"), 1);
      Value("NoiseScroll", Constant(noise.Map("scrollSpeed")), 0);
    }
    if (Module("SizeModule") is { } sizes) {
      Expect(sizes.Text("separateAxes") == "0", "a size per axis");
      Set("SizeOverLifetime", Curve(sizes.Map("curve")));
    }
    if (Module("ColorModule") is { } colors) {
      Expect(colors.Map("gradient").Text("minMaxState") == "1", "a random gradient");
      if (UnityCurve.Gradient(colors.Map("gradient").Map("maxGradient")) is { } gradient) {
        Set("ColorOverLifetime", _scene.Internal("Gradient", gradient));
      }
    }

    var materials = Materials(rendererDocument);
    Expect(renderer.Text("m_Enabled") == "1" && renderer.Text("m_SortMode") == "3" && renderer.Text("m_MaxParticleSize") == "0.5", "a renderer setting");
    Value("Render", mode switch { "0" => 0, "1" => 1, "2" => 2, "4" => 3, "5" => 4, _ => throw new InvalidDataException($"the render mode {mode} is not converted") }, 0);
    if (mode == "1") {
      Expect(renderer.Text("m_CameraVelocityScale") == "0", "stretching by the camera's velocity");
      Value("LengthScale", Number(renderer, "m_LengthScale"), 1);
      Value("VelocityScale", Number(renderer, "m_VelocityScale"), 0);
    }
    if (mode == "4") {
      Set("Mesh", Mesh(renderer.Map("m_Mesh")));
      if (renderer.Text("m_RenderAlignment") == "2") {
        Set("AlignToNode", "true");
      }
    }
    if (mode != "5") {
      Set("Material", Material(materials[0]));
    }
    if (Module("TrailModule") is { } trail) {
      Expect(trail.Text("mode") == "0" && trail.Text("ratio") == "1" && trail.Text("worldSpace") == "0" && trail.Text("textureMode") == "0" && trail.Text("dieWithParticles") == "0"
        && trail.Text("sizeAffectsWidth") == "0" && trail.Text("sizeAffectsLifetime") == "0" && trail.Text("inheritParticleColor") == "1", "a trail setting");
      Set("TrailMaterial", Material(materials[1]));
      Set("TrailLifetime", Text(Constant(trail.Map("lifetime"))));
      Set("TrailMinDistance", Text(Number(trail, "minVertexDistance")));
      Set("TrailWidth", Curve(trail.Map("widthOverTrail")));
      if (UnityCurve.Gradient(trail.Map("colorOverTrail").Map("maxGradient")) is { } gradient) {
        Set("TrailColor", _scene.Internal("Gradient", gradient));
      }
    }
    return text.ToString();
  }
}
