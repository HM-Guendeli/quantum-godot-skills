namespace Unity2Godot;

using System.Text;
using Quantum;
using Quantum.Prototypes;

/// <summary>
/// An entity prefab as a Godot entity prototype scene: the entity's <c>Node3D</c>, its <c>QuantumEntityView</c> and a
/// <c>QuantumEntityPrototype</c> with the prefab's components and physics. The visuals are added later, by hand.
/// </summary>
static class EntityScene {
  /// <summary>
  /// The GUIDs of the prefabs' entity prototypes. Unity derives them on import and stores them nowhere, so they are
  /// read off the assets that use them: the skill, projectile or menu character named in the comment. The remaining
  /// prefabs (SpawnPoint, Dummy, LavaVent, HealingFont) are only placed in the level; they get GUIDs of their own.
  /// </summary>
  static readonly Dictionary<string, long> PrototypeGuids = new() {
    ["Player-Skeleton"] = 1315509130818126017,   // MenuUI, character "Skeleton"
    ["Player-Mage"] = 1420444199255397864,       // MenuUI, character "Mage"
    ["Firebomb"] = 1402902967351401229,          // Firebomb-Skill
    ["Fireball"] = 1467580088651198893,          // Fireball-Skill
    ["PiercingBolt"] = 1386593816002387683,      // PiercingBolt-Skill
    ["VenomDart"] = 1445693084932155505,         // VenomDart-Skill
    ["Chakram"] = 1528954151462530457,           // Chakram-Skill
    ["Firestorm"] = 1312437386082018323,         // Firestorm-Skill, SpawnEntityAction (the meteor)
    ["Ember"] = 1500614354787583863,             // Firestorm-Projectile, SpawnProjectilesEffect
    ["ToxicCloud"] = 1305226113932705603,        // ToxicCloud-Skill
    ["CinderTrail"] = 1288129983136917792,       // CinderTrail-Skill
  };

  public static string Convert(UnityProject project, string prefab) {
    var name = Path.GetFileNameWithoutExtension(prefab);
    var documents = project.Documents(prefab);
    var prototype = documents.Single(d => d.ScriptType == "Quantum.QuantumEntityPrototype").Body;
    var gameObjectId = prototype.Map("m_GameObject").Text("fileID");
    var gameObject = documents.Single(d => d.FileId == gameObjectId).Body;
    var own = documents.Where(d => d.ClassId != 1 && !d.Stripped && d.Body.Map("m_GameObject")?.Text("fileID") == gameObjectId).ToList();
    CheckTransform(prefab, own.Single(d => d.TypeName is "Transform" or "RectTransform").Body);
    if (prototype.Text("TransformMode") != "1") {
      throw new InvalidDataException($"{prefab}: not a 3D entity");
    }

    var view = own.Any(d => d.ScriptType == "Quantum.QuantumEntityView");
    var scene = new StringBuilder();
    scene.Append("[gd_scene format=3]\n\n");
    if (view) {
      scene.Append("[ext_resource type=\"Script\" path=\"res://addons/quantum/Runtime/Views/QuantumEntityView.cs\" id=\"1_view\"]\n");
    }
    scene.Append("[ext_resource type=\"Script\" path=\"res://addons/quantum/Runtime/Authoring/QuantumEntityPrototype.cs\" id=\"2_prototype\"]\n");
    scene.Append("[ext_resource type=\"Script\" path=\"res://addons/quantum/Runtime/Authoring/QuantumComponentList.cs\" id=\"3_components\"]\n\n");
    scene.Append("[sub_resource type=\"Resource\" id=\"Components\"]\nscript = ExtResource(\"3_components\")\n").Append(Components(project, prefab, documents)).Append('\n');
    scene.Append($"[node name=\"{name}\" type=\"Node3D\"]\n\n");
    if (view) {
      scene.Append($"[node name=\"View\" type=\"Node\" parent=\".\"]\nscript = ExtResource(\"1_view\")\nViewGuid = {NewGuid(prefab + "|View")}\n");
      // The names of Unity's QuantumEntityViewBindBehaviour have the same values.
      scene.Append($"BindBehaviour = {own.Single(d => d.ScriptType == "Quantum.QuantumEntityView").Body.Text("BindBehaviour")}\n\n");
    }
    scene.Append("[node name=\"Prototype\" type=\"Node\" parent=\".\"]\nscript = ExtResource(\"2_prototype\")\nComponents = SubResource(\"Components\")\n");
    scene.Append($"PrototypeGuid = {(PrototypeGuids.TryGetValue(name, out var guid) ? guid : NewGuid(prefab + "|EntityPrototype"))}\n");
    scene.Append(Physics(project, prefab, prototype, gameObject));
    return scene.ToString();
  }

  /// <summary>The properties of a <c>QuantumComponentList</c> with the components of the prefab's entity.</summary>
  public static string Components(UnityProject project, string prefab, List<UnityDocument> documents) {
    var writer = new PropertyWriter(project, prefab, new YamlMap());
    var gameObjectId = documents.Single(d => d.ScriptType == "Quantum.QuantumEntityPrototype").Body.Map("m_GameObject").Text("fileID");
    var components = documents.Where(d => !d.Stripped && d.Body.Map("m_GameObject")?.Text("fileID") == gameObjectId)
      .Where(d => d.ScriptType.StartsWith("Quantum.QPrototype", StringComparison.Ordinal))
      .Select(d => (Type: PropertyWriter.FindType($"Quantum.Prototypes.{d.ScriptType["Quantum.QPrototype".Length..]}Prototype")
        ?? throw new InvalidDataException($"{prefab}: unknown component {d.ScriptType}"), Data: d.Body.Map("Prototype") ?? new YamlMap()))
      .ToList();
    writer.Line("Components/count", components.Count.ToString());
    for (var i = 0; i < components.Count; ++i) {
      writer.Component(components[i].Type, components[i].Data, $"Components/{i}");
    }
    return writer.Text;
  }

  /// <summary>The physics settings, which Unity's <c>QuantumEntityPrototype</c> turns into component prototypes itself.</summary>
  static string Physics(UnityProject project, string prefab, YamlMap prototype, YamlMap gameObject) {
    var writer = new PropertyWriter(project, prefab, new YamlMap());
    foreach (var unsupported in new[] { "NavMeshPathfinder", "NavMeshSteeringAgent", "NavMeshAvoidanceAgent" }) {
      if (Enabled(prototype.Map(unsupported))) {
        throw new InvalidDataException($"{prefab}: {unsupported} is not converted");
      }
    }
    var collider = prototype.Map("PhysicsCollider");
    if (!Enabled(collider)) {
      return "";   // no body and no callbacks without a collider
    }
    if (!UnityProject.IsNull(collider.Map("SourceCollider")) || collider.List("SourceColliders") is { Count: > 0 }) {
      throw new InvalidDataException($"{prefab}: source colliders are not converted");
    }
    writer.Object(typeof(PhysicsCollider3DPrototype), new YamlMap {
      ["ShapeConfig"] = collider["Shape3D"],
      ["IsTrigger"] = collider["IsTrigger"],
      ["PhysicsMaterial"] = collider["Material"],
      ["Layer"] = collider.Text("LayerSource") == "0" ? gameObject["m_Layer"] : collider["Layer"],
    }, "PhysicsCollider3D/");

    var body = prototype.Map("PhysicsBody");
    if (Enabled(body) && collider.Text("IsTrigger") == "0") {
      var data = new YamlMap {
        ["Config"] = QEnum(body.Text("Config3D")),
        ["CenterOfMass"] = body["CenterOfMass3D"],
        ["ExplicitInertiaTensor"] = body["ExplicitInertia3D"],
        ["ParametricInertiaShape"] = body["ParametricInertiaShape3D"],
      };
      data["RotationFreeze"] = QEnum(body.Text("RotationFreeze"));
      foreach (var key in new[] { "InertiaMode", "Mass", "Drag", "AngularDrag", "InertiaScale", "GravityScale" }) {
        data[key] = body[key];
      }
      writer.Object(typeof(PhysicsBody3DPrototype), data, "PhysicsBody3D/");
    }
    if (collider.Map("CallbackFlags").Text("Value") != "0") {
      writer.Object(typeof(PhysicsCallbacks3DPrototype), new YamlMap { ["CallbackFlags"] = collider["CallbackFlags"] }, "PhysicsCallbacks3D/");
    }
    return writer.Text;
  }

  /// <summary>The authoring component stores a plain enum where the prototype has a <c>QEnum</c>, an object with a <c>Value</c>.</summary>
  static YamlMap QEnum(string value) => new() { ["Value"] = value };

  static bool Enabled(YamlMap settings) => settings?.Text("IsEnabled") == "1";

  static void CheckTransform(string prefab, YamlMap transform) {
    var scale = transform.Map("m_LocalScale");
    if (!UnityProject.IsNull(transform.Map("m_Father")) || scale.Text("x") != "1" || scale.Text("y") != "1" || scale.Text("z") != "1") {
      throw new InvalidDataException($"{prefab}: the entity must be the unscaled root of its prefab");
    }
  }

  /// <summary>A GUID that is the same in every run: the hash of <paramref name="name"/> without Quantum's reserved bits.</summary>
  static long NewGuid(string name) {
    for (var i = 0; ; ++i) {
      var guid = new AssetGuid((long)(UnityProject.Hash64($"{name}|{i}") & 0x0FFF_FFFF_FFFF_FFFF));
      if (guid.IsValid && !guid.IsDynamic && !guid.IsRuntimeGenerated && (guid.Value & AssetGuid.ReservedBits) == 0) {
        return guid.Value;
      }
    }
  }
}
