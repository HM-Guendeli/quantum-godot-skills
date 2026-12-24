# Plan: porting Quantum Skills (3.1.0) to Quantum Godot

Source: `~/Downloads/quantum-unity-skills` (`com.photonengine.quantum-skills` 3.1.0).
Target: this project (Godot 4.8 .NET, Quantum Godot addon). During the port it also had Quantum Starter's samples, which this
plan refers to; they are deleted now (see "Cleanup").

## What's in the addon

| Part | Size | Where it goes |
|---|---|---|
| `Runtime/Simulation` (skills, auras, zones, projectiles, targets, conditions, actions, effects, 6 `.qtn`) | ~110 files, ~12k lines | `QuantumUser/Simulation/Skills/` |
| `Runtime/View` (`SkillsView`, `AurasView`, `IViewObjectPool`, `EEventPhase`, 4 generated `QPrototype*`, 1 gizmo) | ~1.6k lines | `addons/quantum_skills/Runtime/` (game assembly) |
| `Editor` (property drawers: module picker, `EnableIf`, `TickFields`, `ChargeFields`, `OverrideProperty`, tooltips) | small | `addons/quantum_skills/Editor/` (later, optional) |
| `Samples~/AssetObject.Loaded` (partials adding `Loaded()` to modules) | 9 files | simulation, unchanged, opt-in |
| `Samples~/Arena` (31 lessons) | 108 `.cs` (≈2.2k sim, ≈5.6k view lines), 304 prefabs, 234 FBX, 231 mats, 134 PNG, 108 assets, 35 `.anim`, 15 `.qprototype`, 9 shaders, 1 scene, 1 animator controller, 1 input actions, 1 font, **no audio** | `Arena/` |

The precedent is the KCC addon: its simulation lives in `QuantumUser/Simulation/KCC/` (picked up by the glob
in `Quantum.Simulation.Dotnet.csproj.include`) and its assets in `KCC/AssetDB/`. Skills follows the same layout.

---

## 1. Simulation: almost a verbatim copy, with one seam

### Why a straight copy works
- Copy `Runtime/Simulation/**` (without `.meta`, `.asmref` or `.DS_Store`) to `QuantumUser/Simulation/Skills/`.
  The include glob compiles every `.cs`, and `QtnFileWatcher` regenerates `QuantumUser/Simulation/Generated/*` from the
  `.qtn` files.
- `using UnityEngine;` / `using UnityEngine.Scripting;` compile, because `Quantum.Engine.dll` ships the
  `UnityEngine.Dummy`, `UnityEngine.Scripting.Dummy` and `UnityEngine.Serialization.Dummy` shims. `[SerializeReference]`,
  `[Preserve]`, `[Space]`, `[Header]`, `[RangeEx]`, `[Tooltip]` and `[HideInInspector]` resolve to the `Quantum.*`
  attribute copies.
- Every Unity-only piece is already behind `#if QUANTUM_UNITY` / `UNITY_*`: the `MonoBehaviour` base of the view objects,
  the `PropertyAttribute` base of the editor attributes, the prefab validation in `Loaded`, `AutoStaticsCleanup` and the
  editor-only bits of `SkillModuleUtility`.
- The asset codec already handles everything the configs use: `FP`, `AssetRef<T>`, enums, `[Serializable]` structs, and
  polymorphic `[SerializeReference]` arrays (written as `Name/<i>/__type` plus fields, nested too, as in
  `ApplyEffectAction.Effect` / `.Target`).
- 3D coordinates map one to one (`GodotSpace`, DEC-055: Quantum forward +Z is Godot's `ModelFront`), so the `FP`
  offsets, angles and directions in the Unity configs copy as they are.

### The seam: view-only data inside simulation assets
On the non-Unity path, `SkillConfig.ViewObjects : SkillViewObject[]` and `AuraConfig.ViewObjects : AuraViewObject[]`
are plain, non-`[Serializable]` classes. The codec then **can't store them** and logs an error once per type. The
sample does the same thing in `SkillConfig.Arena.cs` / `AuraConfig.Arena.cs` (`AnimationClip TriggerAnimation`,
`Texture Icon`, `DisplayName`, `Tooltip`, `AimRadius`, `IsDebuff`), all under `#if QUANTUM_UNITY`. Without a fix,
Godot configs have no VFX, icons or names.

**Recommendation:** make the non-Unity `#else` branch serializable, and change nothing else.

```csharp
#if QUANTUM_UNITY
    public partial class SkillViewObject : UnityEngine.MonoBehaviour
#else
    [System.Serializable]
    public partial class SkillViewObject
#endif
    {
#if !QUANTUM_UNITY
        /// Scene spawned for this entry (a "uid://" string, so moving the file doesn't break it). View-only.
        public string Scene;
#endif
        // SpawnEvent, SpawnFrame, CancelTime, AutoDespawn, DestroyDelay, AttachToOwner: unchanged, already shared
```

With that change the spawn settings become per-entry fields of the config, which the inspector edits inline as
`ViewObjects/<i>/...`. The Godot node no longer has to repeat them, and `SkillsView` can read `SpawnEvent` without
instantiating the scene first. That matters: Unity reads the prefab's component fields directly, while Godot would
need to instantiate a template or walk `SceneState` to get them.

Do the same for the sample's partials with an `#else` branch: `string Icon` (uid), `string TriggerAnimation` /
`ActiveAnimation` (animation names in the character's `AnimationLibrary`), plus `DisplayName`, `Tooltip`, `AimRadius`
and `IsDebuff`.

Alternatives I'd reject:
- **A Godot-side side table** (a `Resource` mapping config GUID → scenes) keeps the simulation byte-for-byte
  identical, but it splits each skill's data across two files and still logs the codec errors.
- **Making view objects entity views** (registering their scenes in the view registry by `ViewGuid`) needs changes
  to the baker and the registry, for no real benefit.

Strings in simulation assets are safe for determinism: the simulation never reads them, and Unity's prefab references
sit in the same place. Only the asset's serialized form changes, not the frame state, so checksums aren't affected.

### Steps
1. Copy the sources and drop the `.asmref` files. Build `Quantum.Simulation.Dotnet`, then let codegen regenerate.
   Check that `Skills`, `Auras`, `SkillZone` and `SkillProjectile` appear in `Quantum.CodeGen.*.cs`, and that the
   `EventSkill*` / `EventAura*` events exist.
2. Apply the seam edit above (2 files, plus 2 in the sample). Keep it as a small patch so the next Unity drop can be
   re-applied.
3. Register the systems: the addon has only two, `SkillSystem` (skills, zones, projectiles) and `AuraSystem`. Both
   go into a new `SystemsConfig-Arena.tres`.
4. Port the existing NUnit setup: `Quantum.Dotnet/Quantum.Simulation.Dotnet.Tests/Skills/` runs a headless session
   with a few configs (activate → cooldown → charges; an aura stacking and ticking; a projectile hit). This catches
   codec and asset-loading mistakes long before any visuals exist.
5. **Determinism cross-check (strongly recommended):** both engines run the same `Quantum.Engine.dll`. Keep the
   **Unity asset GUIDs** (`Identifier.Guid.Value`) when converting assets (§4). Then record a replay with checksums in
   the Unity Arena and play it back in a Godot test (`InitForReplay`), comparing checksums. Any mismatch points to an
   asset conversion error, which you won't find any other way. With matching GUIDs, Unity and Godot clients could even
   share a room.

Arena simulation scripts (`Scripts/Simulation/**`, `Examples/**/Scripts/*.cs`, 8 `.qtn`) copy to
`QuantumUser/Simulation/Arena/` the same way. `CommandSetup.Arena.cs` and the `RuntimePlayer` / `RuntimeConfig`
partials need merging with the starter's `Common/` partials rather than overwriting them.

---

## 2. Client: `SkillsView` / `AurasView` on the Godot `QuantumEntityView`

Unity's views derive from `QuantumEntityViewComponent`, which doesn't exist in the port. The Godot extension point
is **`IEntityViewListener`**: a node inside the view scene, found by the view in `_Ready`, which gets
`OnActivate(view, frame)`, `OnUpdateView(view)`, `OnDeactivate(view)` and `OnGameChanged(view)`.

```
Player.tscn
├─ Node3D (root)
│  ├─ PlayerView        : QuantumEntityView
│  ├─ SkillsView        : Node, IEntityViewListener   ← ported
│  ├─ AurasView         : Node, IEntityViewListener   ← ported
│  └─ Model / AnimationTree / ...
```

Translation table for the two ~700-line classes (the logic of the pending, active, predicted and destroy queues is
kept as is):

| Unity | Godot |
|---|---|
| `QuantumEntityViewComponent` base, `EntityRef`, `Game`, `VerifiedFrame`, `PredictedFrame`, `IsActive` | store the `QuantumEntityView` from `OnActivate`; forward its properties; `IsActive` = bound between activate and deactivate |
| `OnInitialize()` with `QuantumCallback/QuantumEvent.Subscribe(this, …)` | subscribe in `OnActivate` with `view.SubscribeEvent/SubscribeCallback` (removed automatically on deactivation). `CallbackEventCanceled`, `CallbackEventConfirmed` and `CallbackGameResynced` are global callbacks: use `QuantumCallback.Subscribe(this, …)` and unsubscribe in `_ExitTree` |
| `Awake` / `OnDestroy` | `_Ready` / `_ExitTree` (or `Dispose`) |
| `Time.time` | `Time.GetTicksMsec() / 1000.0` (Unity's `Time.time` is scaled, so accumulate `delta` from `_Process` if time scale matters) |
| `GameObject.Instantiate(prefab, pos, rot, parent)` | `ResourceLoader.Load<PackedScene>(entry.Scene).Instantiate<SkillViewObject>()`, `parent.AddChild(node)`, then set `GlobalTransform`. Cache the `PackedScene` per uid, like `EntityViewManager` does; mind the cache and GC note in `Views/README.md` (DEC-134) |
| `AttachToOwner = false` → no parent | add to a world holder (the `EntityViewManager`'s parent or `GetTree().CurrentScene`) |
| `transform.SetParent(null, true)` on despawn | `node.Reparent(holder, keepGlobalTransform: true)` |
| `GameObject.Destroy` | `QueueFree()` |
| `IViewObjectPool<T>.Get(prefab, Vector3, Quaternion, Transform)` | `Get(PackedScene scene, Transform3D xform, Node3D parent)`. `Return` is unchanged |
| C# events `SkillTriggered`, … with `EventKey` / `SkillRef` parameters | **keep C# events**: these structs aren't Variants, so they can't be Godot `[Signal]`s. Add GDScript-facing signals later only if needed (DEC-025 bridge) |
| `QPrototypeSkills/Auras/SkillZone/SkillProjectile` (generated Unity authoring components) | **nothing to port**: `QuantumComponentList` already lists `Quantum.Prototypes.SkillsPrototype` etc. through `__type` |
| `QPrototypeSkillProjectile.Gizmos` | optional: draw the radius in the existing `EntityPrototypeGizmoPlugin` |

`SkillViewObject` / `AuraViewObject` (runtime side): the simulation now holds the *settings* class (`SkillViewObject`,
§1), so the Godot node needs another name. Use **`SkillViewObjectNode : Node3D`** / `AuraViewObjectNode`, the root
script of every VFX scene, with `Game`, `Skill`, `Config`, `Entry` (the settings), `IsSpawned`, `TryGetSkill`, and the
`Initialized` / `Deinitialized(reason, delay)` C# events. Keep the namespace `Quantum.Addons.Skills`.

**Assembly placement:** the view code must live in the Godot game assembly (it references Godot), so put it under
`addons/quantum_skills/Runtime/`, as a sibling plugin of `addons/quantum` with its own `plugin.cfg`. Nothing goes
under `QuantumUser/**`, which `DefaultItemExcludes` keeps out of the game assembly.

**Editor (optional, last):** the inspector already offers a `__type` dropdown for `[SerializeReference]` fields. The
Unity drawers (module picker submenus, `EnableIf`/`VisibleIf` greying, `TickFields`/`ChargeFields` grouping,
`InspectorTooltip` text) can become an `EditorInspectorPlugin` that reads the same attributes through reflection,
extending `QuantumInspectorPlugin`. They're comfort, not correctness.

---

## 3. Client: the sample's MonoBehaviours (47 view scripts)

**Rule for "one script per node":** a Unity prefab with N components becomes one node per behaviour. The behaviour
that *owns the identity* (view, view object, UI root) is the script on the root or on the `QuantumEntityView`. Every
other behaviour is a small child `Node` (or the node type it was decorating). It finds its owner with an `[Export]`
`NodePath`, or `GetParent<T>()` / `Owner`, and subscribes to the owner's events. Prefer `[Export]` references over
`GetNode` strings, as the starter's `PlayerView` does.

| Unity script(s) | Godot node | Notes |
|---|---|---|
| `PlayerView`, `DummyView` | `QuantumEntityView` subclasses | follow `Platformer/PlayerView.cs` |
| `PlayerAnimator` (PlayableGraph: AnimatorController plus layered trigger/active clips from the config) | `AnimationTree` with root `AnimationNodeBlendTree`: Locomotion `StateMachine` → `OneShot` ("Trigger") → `Blend2`/`Transition` ("Active"); a small script sets the clip names from `TriggerAnimation`/`ActiveAnimation` | make the tree root `resource_local_to_scene` (or duplicate it per instance) before changing `AnimationNodeAnimation.animation` at runtime, otherwise every character changes. Upper-body masking: `filter_enabled` on the OneShot |
| `PlayerCamera`, `VFXCameraShake` | `Camera3D` (+ `SpringArm3D`), shake through `Camera3D.HOffset/VOffset` or a parent offset with `FastNoiseLite` | reuse the starter's TPC camera code |
| `PlayerInput`, `UIControls`, `UITouchLook`, `ArenaInput.inputactions` | the starter's `Common/PlayerInput.cs` pattern + `[input]` actions in `project.godot` | the sample's `Input.qtn` defines the fields; mouse aim → `Camera3D.ProjectRayOrigin/Normal` intersected with the ground plane |
| `PlayerAiming`, `VFXAimTarget`, `VFXAimPoint`, `VFXNearestTarget`, `VFXGround` | `Node3D` children with `MeshInstance3D` decals/quads | Godot `Decal` works well for ground rings |
| `PlayerLights` | `OmniLight3D` | |
| `VFXSkinOverlay` | sets `GeometryInstance3D.MaterialOverlay` on the character meshes | maps directly to Unity's extra-material pass |
| `VFXStopOnDespawn`, `VFXSpawnOnDestroy`, `VFXSpawnOnHeal`, `VFXHitEffects`, `VFXProjectileImpact`, `VFXProjectileTrail`, `VFXTether`, `VFXSpinner`, `Rotator`, `DestroyAfter` | small child `Node`/`Node3D` listeners of `SkillViewObjectNode.Deinitialized` or of view events | "stop on despawn" = `GpuParticles3D.Emitting = false` and let `DestroyDelay` cover the lifetime. Tether/beam = stretched quad or cylinder + shader (the sample has no Line/TrailRenderer) |
| `VolumeFade` (URP Volume) | `WorldEnvironment` property tween, or a full-screen `ColorRect` shader | |
| `FrameRateUpdater` | `Engine.MaxFps` | |
| UI: `GameUI`, `UISkillBar`, `UISkillSlot`, `UICastBar`, `UIFillBar`, `UIAuraIcon`, `UIPlayerFrame`, `UITooltip(+Trigger)`, `UISkillPicker`, `UISkillManagement`, `UIHitIndicator` (TMPro, uGUI, EventSystems) | `Control` scenes: `TextureRect`, `TextureProgressBar` (radial fill for cooldowns), `Label`/`RichTextLabel`, a `Theme` with the Lilita One font; tooltips via `_MakeCustomTooltip` or a custom panel | read state with the addon's preview queries in `_Process` (or a view update), not from events |
| `EntityUI`, `UIFloatingText` (world space) | `Label3D`/`Sprite3D` (billboard), or a 2D `Control` placed with `Camera3D.UnprojectPosition` | floating text: `Label3D` + `Tween` |
| `MenuUI`, `MenuConnection`, `MenuCharacter` | reuse the starter's `MainMenu`/`GameMenu` + `QuantumSessionStarter` | adds the third game to `MainMenu` |
| `SkillsManagementZone` | `Area3D` (view-only trigger) or simulation zone + UI | |
| `ViewContext` | a scene-level `Node` (or autoload) holding local player, camera and UI refs | |
| `ReadMe` (+ `ReadMeEditor`, `ArenaSceneLoader`) | convert the 31 `*-ReadMe.asset` to `README.md` per lesson; drop the editor scripts | |

---

## 4. Assets

Copy the raw files first (`Arena/_Unity/`, with a `.gdignore` so Godot doesn't import FBX/`.mat` junk). Then convert
into `Arena/` category by category. Most of this can be scripted: Unity YAML is regular, and `.meta` files give the
GUID → file map that every reference resolves through. Write the converters as one-off C#/.NET or Python tools in a
`tools/unity2godot/` folder, run outside Godot.

**Step 0, a GUID map:** parse every `*.meta` into `guid → (path, importer settings)` and emit
`guid → res://` once. Everything below depends on it.

### 4.1 Simulation assets (108 `.asset`: 28 skills, 9 auras, 6 projectile, 4 zone configs, plus map and misc)
- Converter: Unity YAML → `QuantumAsset` `.tres` (`AssetType`, `Guid` = **the Unity GUID value**, then codec
  properties). The mapping is mechanical: `{RawValue: n}` → `n`, `AssetRef` `{Id: {Value}}` → GUID, and a
  `[SerializeReference]` `rid` → `Name/__type = "<ns>.<class>"` with the `references.RefIds[rid].data` fields
  inlined recursively. `ViewObjects: {fileID, guid}` → `ViewObjects/<i>/Scene = uid://…` (the converted scene) plus the
  spawn settings read from the prefab's `SkillViewObject` component block.
- Watch out for shared `rid`s. I didn't find any at the top level of the skill, aura, projectile and zone assets, but
  nested references weren't checked. The codec stores by value, so shared references would split into copies.
- Rebuild the asset index (`QuantumAssetIndexBuilder`) and run the NUnit tests from §1.
- `ArenaMap.asset` (+ `_mesh`): either rebake from the rebuilt level (§4.6, the native path) or convert it as Quantum
  data for exact parity with Unity. Rebaking is cleaner; converting is what the replay cross-check needs.
- `.qprototype` (15): become entity prototype scenes (`QuantumEntityPrototype` + `QuantumComponentList`; see
  `Platformer/Player.tscn`). For the 4 with views (Player-Mage, Player-Skeleton, Dummy, SpawnPoint), the prototype and
  the view share one scene. Projectiles and zones get their own scenes with a small view.

### 4.2 Models and animation (234 FBX, KayKit, CC0)
- Godot 4.3+ imports FBX natively (ufbx), but KayKit also publishes **glTF** versions of the same packs. Download
  those: materials and skins import more reliably. Keep the Unity FBX only as a fallback.
- `KayKit-Character-Animations/Rig_Medium_*.fbx`: import with *Import As → AnimationLibrary* and give every library
  the same skeleton bone names as the Adventurers/Skeletons characters (all share `Rig_Medium`), so no retargeting is
  needed. If names differ, use a `BoneMap`/`SkeletonProfileHumanoid` retarget in the import settings.
- `PlayerAnimations.controller` (6 states) → a hand-made `AnimationNodeStateMachine` `.tres` (see
  `Platformer/PlayerAnimator.tres`). It's too small to justify a converter.
- `.anim` (35, mostly VFX: transform, scale and material-property curves) → a converter to `Animation` `.tres` on an
  `AnimationPlayer` with autoplay. Track paths: `Child:position`, `Child:scale`,
  `Child:surface_material_override/0:shader_parameter/<name>`. Easiest is to **sample** each Unity curve at 60 Hz into
  linear keys instead of translating Hermite tangents.

### 4.3 Shaders (9 HLSL/URP) and materials (231)
- Port the 9 shaders by hand to `.gdshader` (spatial, `unshaded` for VFX): `Particle` (157 mats), `Ring` (28),
  `Emissive` (15), `Beam` (5), `Overlay`, `Cloth`, `Surface`, `Cracks`, `Skybox` (→ `sky` shader). They're small VFX
  shaders. HLSL → GLSL-ish: `TEXCOORD`→`UV`, `_Time.y`→`TIME`, soft fade → `hint_depth_texture` + linearised depth,
  `[HDR]` colours → `source_color` + an intensity uniform.
- Unity's per-material `_SrcBlend/_DstBlend/_Cull/[Toggle]` keywords are **render state**, which Godot can't set from
  a uniform. Generate variants (`Particle.add.gdshader`, `Particle.mix.gdshader`, …) that `#include` a shared
  `.gdshaderinc` body, and pick the variant per material during conversion (`blend_add`, `blend_mix`,
  `blend_premul_alpha`, `cull_*`).
- Material converter: `.mat` YAML `m_SavedProperties` (`m_TexEnvs`, `m_Floats`, `m_Colors`) + `m_ValidKeywords`
  → `ShaderMaterial` `.tres` with `shader_parameter/<name>`; textures through the GUID map.
- The URP/Lit materials (KayKit characters and dungeon, roughly 12) → `StandardMaterial3D`: `_BaseMap`→albedo,
  `_Smoothness`→`roughness = 1 − s`, `_Metallic`, `_EmissionColor`. With the glTF packs these mostly come for free.

### 4.4 Particle systems (47 VFX prefabs): the hardest part
- Target `GPUParticles3D` + `ParticleProcessMaterial` (the starter uses `CPUParticles3D`, which is fine for small
  effects and converts with one click). Module mapping: shape → `emission_shape`; start speed/size/colour/lifetime →
  `initial_velocity`, `scale`, `color`, `lifetime`; *over lifetime* curves → `CurveTexture` / `GradientTexture1D`; burst
  → `one_shot` + `explosiveness`; texture sheet → `anim_*` + `billboard_mode = particles` with
  `particles_anim_h/v_frames`; noise → `turbulence_*`; sub-emitters → `sub_emitter`; simulation space → `local_coords`;
  renderer mesh/billboard → `draw_pass_1` (`QuadMesh` with the converted material).
- A converter can get about 80% of the way for the common modules. Plan on **hand-tuning every effect** side by side
  with Unity (screen-record both). Schedule this by lesson, not by file.
- Lights in VFX prefabs (2) → `OmniLight3D` with an `AnimationPlayer` fade.

### 4.5 Textures, font, audio
- 134 PNG: copy as they are, and set import flags from the `.meta` `textureType` (normal map → `compress/normal_map`;
  sprites/UI → no mipmaps, `Lossless`; VFX → mipmaps on). Kenney Particle Pack is used as is.
- `LilitaOne.ttf` → `FontFile` in a `Theme` (like `Common/UITheme.tres`).
- Audio: **none** in the sample.

### 4.6 Prefabs (304) and the scene
- Most of the 304 are KayKit wrapper prefabs: use the imported `.glb` scenes directly (or inherited scenes when a
  collider or material override was added). Only about 60 prefabs need real work: 4 entities, 47 VFX, 14 UI.
- A VFX prefab becomes a `.tscn` with root `SkillViewObjectNode` (Node3D) → model/quads/particles + `AnimationPlayer`
  + listener children (§3).
- `Arena.unity` (12.7k YAML lines) becomes an `Arena.tscn` converter: read `PrefabInstance` blocks (`m_SourcePrefab`
  GUID + `m_Modifications` for `m_LocalPosition/Rotation/Scale`) and plain GameObjects. Emit `instance=` nodes with
  transforms copied component by component (DEC-055), static colliders as `QuantumStaticCollider` nodes, under a
  `QuantumMap` node with `EntityViewManager` + `QuantumSessionStarter`. Lesson stations (dummies, spawn points) become
  `QuantumEntityPrototype` nodes.
- **Check handedness on one asymmetric piece first.** The port maps Quantum ↔ Godot one to one, and both engines
  convert FBX/glTF to their own handedness on import. So copying Unity scene transforms component by component may
  produce a mirrored layout or mirrored-looking rotations. Place one asymmetric prop (a door frame, a staircase)
  through the converter, compare with Unity and fix the formula before converting the whole scene. Simulation data
  isn't affected either way: it stays in Quantum space.

---

## Order of work (each milestone runnable)

| # | Milestone | Done when |
|---|---|---|
| M1 ✅ | Simulation copy + seam patch + systems config + NUnit tests | the tests pass headless; codegen is clean; no codec errors (see *M1 notes*) |
| M2 ✅ | `SkillsView`/`AurasView`/`SkillViewObjectNode`/pool in `addons/quantum_skills` | a capsule test scene with 2 hand-authored skill `.tres` spawns, cancels and despawns placeholder VFX. Tested in the editor and accepted; the online run with lag waits for an AppId (see *M2 notes*) |
| M3 ✅ | Tooling: GUID map, asset converter (§4.1), prototype scenes | all Quantum assets in `.tres` with Unity GUIDs; asset index builds. Done; **the Unity-replay checksum test is open**, it needs a recording from Unity (see *M3 notes*) |
| M4 ✅ | Characters: FBX import, animation libraries, `AnimationTree`, `PlayerView`, input, camera | player moves, aims and plays trigger/active clips. Done, see *M4 notes* |
| M5 ✅ | Arena level (scene converter, rebake) + menu entry | the level plays locally and online. Done locally; **the online run waits for an AppId** (see *M5 notes*) |
| M6 ✅ | Shaders, materials, `.anim`, VFX scenes **per lesson** (01 Basics → 05 Zones) | each lesson matches Unity side by side. All converted and shown in the level; **not yet compared with Unity**, there are no pictures of it (see *M6 notes*) |
| M7 ✅ | UI (skill bar, cooldowns, auras, cast bar, floating text, tooltips, picker) | the HUD is complete. Not yet compared with Unity side by side |
| M8 ✅ | Optional: inspector plugin for the Skills attributes, projectile gizmo, `AssetObject.Loaded` sample | skill assets are edited as in Unity (see *M8 notes*) |

M1–M3 are mostly mechanical, and the risk is concentrated in M6, where every particle effect needs tuning. Doing
M3's replay checksum test early proves the simulation port before you spend time on visuals.

## M1 notes (done 2026-12-24)

- `QuantumUser/Simulation/Skills/`: the addon's `Runtime/Simulation` unchanged, plus `LICENSE.md` and
  `quantum_skills_build_info.txt`. The only edits are the seam in `Skills/SkillViewObject.cs` and
  `Auras/AuraViewObject.cs`: `[System.Serializable]` and `string Scene` on the non-Unity branch, marked
  `Quantum Godot:`. Re-apply them after a Skills update.
- The activation API (`Skills.ActivateSkill`, `AddSkill`, `DeactivateSkill`, `Auras.AddAura`, `RemoveAura`) and
  `SkillEffect.Process` / `SkillCondition.IsValid` are `internal`: they're meant for game systems and modules in the
  simulation assembly, as in Unity. View code can only use the public queries (`CanActivateSkill`, `HasSkill`,
  `TryGetSkill`, ...) and must activate through input or commands. `Quantum.Simulation.Dotnet.csproj.include` grants
  `InternalsVisibleTo` to the test project only.
- Tests: `Quantum.Dotnet/Quantum.Simulation.Dotnet.Tests/Skills/` (6 tests: prototype order, activation, cooldown and
  refresh, action → aura → expiry, stacking cap, tick count, two-run checksum equality). Run them with `dotnet run --
  --where "namespace == Quantum.SkillsAddon.Tests"`. The projectile and zone tests are deferred to M3: they need
  physics and the sample's movement components.
- Codec: `SkillConfig`, `AuraConfig`, `SkillZoneConfig` and `SkillProjectileConfig` save and reload through
  `QuantumAsset` with no errors, including nested `[SerializeReference]` modules (`Actions/0/Effect/__type`, ...) and
  the patched `ViewObjects/<i>/Scene` + spawn settings.
- `Arena/Configs/SystemsConfig-Arena.tres` (Culling3D, Physics3D, EntityPrototype, PlayerConnected, SkillSystem,
  AuraSystem) was a stand-in; M3 replaced it with the converted `Arena/Settings/ArenaSystemsConfig.tres`.

## M2 notes (2026-12-24)

- **Open:** the online run with lag. It needs a Quantum AppId (`QUANTUM_APP_ID` or `QuantumServerSettings.tres`), which
  this project does not have yet. Start this twice, then look for `Canceled` events and red, shrinking VFX:
  `godot --path . res://SkillsTest/SkillsTest.tscn -- --quantum-online --skills-test-lag=100` (add `--skills-test-bot` to
  let it play by itself). The silence of player 1's pulse is what mispredicts player 2's casts.
- `addons/quantum_skills/` (its `README.md` has the usage): `SkillsView`, `AurasView`, `SkillViewObjectNode`,
  `AuraViewObjectNode`, `IViewObjectPool`, `ViewObjectScenes`, `EEventPhase`. The queue logic of the two views is Unity's,
  line by line, so an update can be diffed against the Unity files.
- Differences from §2: the views subscribe with `QuantumEvent/QuantumCallback.Subscribe(..., onlyWhileProcessing: false)`,
  not `view.SubscribeEvent`, which skips a paused tree and would lose confirmations. Unattached objects are children of
  the `EntityViewManager` (a plain node, so world space, freed with the level). `Owner` is `OwnerEntity`, since a Godot
  node already has an `Owner`.
- `SkillsTest/` + `QuantumUser/Simulation/SkillsTest/`: the capsule level, 2 skills, 2 auras, 5 placeholder VFX scenes.
- The configs name their scenes by path in a string, which Godot does not see as a dependency: an export preset must
  export all resources, or list the VFX scenes.

## M3 notes (2026-12-24)

- **Open: the Unity replay checksum test.** It needs a replay recorded in the Unity Arena, and there is none; this machine
  has Unity but no Quantum Unity SDK. A recording would also not play in this project as it is: the merged input, the
  renamed component and the other games' components change the input bytes and the frame. It needs a simulation build
  with only the Skills and Arena sources under their Unity names (`Input.qtn` and `Movement` as in the sample).
- The converter wrote to `Arena/`, in Unity's folder layout. "108 assets" counted
  every `.asset` file: 53 are Quantum assets (29 skills, 9 auras, 6 projectiles, 4 zones, map, map mesh, physics material,
  simulation and systems config), plus the session config and 31 ReadMes, converted too. The others are 14 VFX meshes,
  8 render pipeline settings and a font (M6, M7). The 15 `.qprototype` became entity prototype scenes without visuals.
- `QuantumUser/Simulation/Arena/`: the sample's simulation. Edits, marked `Quantum Godot:`, except the renames:
  - the component `Movement` is **`ArenaMovement`**, because `Common.qtn` has a `Movement`;
  - a project has one `input`: the starter's got the Arena's `UseSkill` and `Strafe`, so every game's input is larger;
  - `RegisterArenaCommands` is called in `User/CommandSetup.User.cs`;
  - the view-only fields of `SkillConfig.Arena.cs` / `AuraConfig.Arena.cs` exist outside Unity, as strings.
- The sample's partial sets the default global cooldown of **all** skills in the project to 0.5 s.
- The configs name scenes and icons that do not exist until M6/M7. Do not show Arena skills with `SkillsView` before that.
- `TriggerAnimation` / `ActiveAnimation` are plain clip names (`Ranged_Magic_Shoot`), without a library prefix, for M4.
- Unity's baked map was converted too, until M5 baked the level itself. `ArenaSessionConfig` keeps Unity's `PlayerCount = 0`.
- `ArenaSimulationConfig` refers to three default assets of Unity's SDK (character controllers, navmesh agent) that the
  sample neither contains nor uses.
- Tests: `ArenaTests` runs the converted map, configs and prototypes: every skill activates, and the damage, embers,
  zones and walking speed match the sample's descriptions. This covers the projectile and zone tests deferred from M1.

## M4 notes (2026-12-24)

- Play it: `Arena/Scenes/CharacterTest.tscn` (the mage; a skeleton without input and two dummies stand there). It is a
  separate test level; the real one is M5's. Keys: WASD, mouse, wheel, Space, right mouse button strafes, 1-0 (or left mouse button) skills,
  Q/E stances, Escape cancels aiming or a cast, then opens the menu. Gamepad bindings are Unity's.
- **Art:** the Unity sample's own FBX files, not a glTF download. Godot's built-in importer (`fbx/importer=0`, ufbx) reads
  them with the same bone and clip names. The animation files import as `AnimationLibrary`; loop flags come from the
  `.meta` files. Their first import prints `surfaces.is_empty()` errors about meshes that are not used: harmless.
  The texture folders are lower case (`textures/`), as the FBX files name them.
- `Arena/Animations/PlayerAnimations.tres`: `Base` (state machine) → `FullBody` → `UpperBody` (filter: spine and up).
  `PlayerAnimator` duplicates the tree per character and drives it. It keeps the time of the skill clips itself and seeks
  both layers to it, so a mispredicted skill resumes in the middle. The filter starts at `spine`: Unity's
  `UpperBodyRoot` could not be resolved from the prefab, it may be `chest`.
- `Arena/Prefabs/ArenaPlayer.tscn` (`ViewContext`, input, aiming, camera) goes into a level once. Input actions
  (`arena_*`) are added by `ArenaActions` at runtime; a project action of the same name wins.
- The camera and the aiming query Quantum's static colliders, not Godot physics.
- `ViewObjectScenes` now warns, instead of an error, when a view object's scene file does not exist: the Arena's VFX
  come in M6.
- Not ported yet: touch input, key labels and "out of range" messages (M7; `PlayerAiming` raises `Failed` and
  `OutOfRange`), hit flash and the indicator's real shader (M6, a plain ring stands in).
- No Arena skill has two different trigger and active clips.

## M5 notes (2026-12-24)

- **Open:** the online run. It needs a Quantum AppId, as in M2: `godot --path . -- --demo=arena --quantum-online`, twice.
- Play it: main menu → Skills Arena, or `-- --demo=arena`, or run `Arena/Scenes/Arena.tscn`. The player is the mage.
- The scene was converted too: the 29 dungeon prefabs it uses become scenes (FBX + static
  colliders), and `Arena.tscn` keeps Unity's names, hierarchy and transforms.
- **Handedness, settled:** transforms are copied number by number. Unity's importer mirrors a model on x and Godot's does
  not, so every prop's `Model` node has scale x = -1 to match its colliders. The level is the mirror image of Unity's
  screen picture, as in the starter's other levels. M6 has the same rule for VFX meshes.
- The FBX collision meshes come from Unity's baked map, moved back into each prop's own space.
- **The bake matches Unity's map:** all 66 static colliders and 6131 triangles within 1 raw FP unit (1/65536 m), the same
  settings, 8 entities exactly, and the 4 spawn points up to 0.0023 degrees of yaw. The level uses Unity's `MapGuid`, so
  the converted `ArenaMap.tres` and `ArenaMap_mesh.tres` are deleted (they are in git, commit `318ebf9`).
- `Arena/Shaders/Skybox.gdshader`: Unity stores `[HDR]` material colors as linear values. Pass them without `source_color`,
  also in M6. The ambient light is one color (Unity has a gradient), and the glow is tuned by eye, not compared with Unity.
- The lava vents and the healing font work but are invisible until M6; the vents are on the big grates. The skill
  management zone at (-8, 0, -8) comes with its UI in M7, and so does choosing the skeleton.
- `ArenaTests` now run on the baked map: bake before testing.

## M6 notes (2026-12-24)

- **Open:** the comparison with Unity, side by side. The effects were checked against Unity's values, not its picture.
- Converted: 49 effect scenes and the aim indicator, 211 materials, 35 clips, 14 meshes and their textures.
  The nine shaders are in `Arena/Shaders/VFX/`, the view scripts in `Arena/Scripts/View/VFX/`.
- **Particles are `GPUParticles3D`** (`VfxGpuParticles`), but with a process shader of their own instead of the
  `ParticleProcessMaterial` of section 4.4: `Arena/Shaders/VFX/ParticleProcess.gdshader` computes Unity's particle system,
  so Unity's numbers are used as they are, as shader parameters. `GpuParticle.gdshader` turns and stretches the billboards;
  a trail is a child `GPUParticles3D` with `GpuParticleTrail.gdshader`. Noise, drag and the limit of a particle's size on
  the screen approximate Unity's formulas, which are not public. The first version computed the particles in C#
  (`VfxParticles`, deleted). `Particle.gdshader` is for meshes that are not particles.
- Six trail-only systems (Piercing Bolt 2, Chakram 2, Venom Dart, Ember) were left out: they drew nothing.
- HDR colors are linear `Vector4` shader parameters, because a `Color` track or `source_color` would change them. A clip can
  only animate a parameter that its material sets, so the converter writes the shaders' defaults too.
- `moveWithTransform` in Unity's files: 0 is local, 1 is world.
- `VfxGround` finds the floor with the simulation's static colliders, and retries until the simulation answers: the level's
  own zones appear before that. The floor is at 0.05, so an effect at its authored height is hidden under the tiles.
- As in Unity's data: the `Ribbon`/`Rim` trails of PiercingBolt, VenomDart, Chakram and Ember draw nothing (they live 0.03 s
  and do not move), and an impact takes the projectile's rotation, so the rings of Firestorm's embers go into the floor.
- `VFXSpawnOnDestroy` is not ported: no prefab uses it.

## M7 notes (2026-12-24)

- **Open:** the comparison with Unity, side by side, and touch on a real device (only simulated touches were tested).
- Converted: 13 scenes in `Arena/Prefabs/UI/` with Unity's names, rectangles, colors and
  references; the pictures and skill icons. The scripts in `Arena/Scripts/View/UI/` have the names and fields of Unity's.
- `GameUI.tscn` is a part of `ArenaPlayer.tscn`. `EntityUI.tscn` is in the player and dummy scenes: a viewport drawn on a quad
  in the world, so walls hide it, as in Unity.
- `UISliced` replaces `NinePatchRect`, which cannot draw a border smaller than it is in the texture.
- **The menu is still the starter's** (`Common/GameMenu.tscn`), as planned. Unity's own menu is not ported, except the choice of
  the character (`MenuCharacters.tscn`, saved in `user://arena.cfg`) and the blur. Region selection is therefore missing.
  Running `Arena.tscn` directly starts at once with the mage, without a choice.
- In the Arena the menu button is at the top right, and **Enter frees the mouse** (for tooltips and clicks) instead of opening
  the menu; Esc or the gamepad's Start opens it.
- The skill management zone is at (-8, 0, -8). `SkillsManagementZone` nodes can be placed in any level.
- As in Unity: no message during the global cooldown, and a press in the last 0.2 s before a skill is ready is queued.
- The blur approximates Unity's depth of field; its strength is not compared with Unity.
- Godot's `outline_size` is four times the width of the visible outline.

## M8 notes (2026-12-24)

- The plugin `addons/quantum_skills` is now enabled in `project.godot`; its `README.md` describes the inspector. The code
  is in its `Editor/` folder and changes nothing in `addons/quantum`.
- It reads the attributes of the simulation fields, as Unity's drawers do. Tooltips come from the XML documentation file of
  the build instead of the source files, so a changed summary shows after a build.
- `SkillModuleUtility.cs` has a second small edit, marked `Quantum Godot:`: `AssetNameProvider`, which the plugin sets so that
  descriptions show asset names ("Add Aura (IronSkin-Aura)"). In a game it is null and nothing changes. Re-apply it after a
  Skills update.
- Beyond Unity: component types in a module are a menu of names (Godot showed a number), and a view object's scene has a file picker.
- Not ported: `Header`, `Space`, `TextArea` and the `RangeEx` slider, which are not Skills attributes; tooltips of the arrays
  `Conditions`, `Actions` and `ViewObjects` themselves; the gizmo of a projectile in a running game.
- `?` buttons and override toggles sit in the two inline containers that Godot 4.8 puts first in every `EditorProperty`.
  They are not public API: another Godot version may need a change in `SkillsInspectorPlugin.AddInlineControl`, which
  reports an error then.
- `QuantumUser/Simulation/SkillsLoaded/`: the sample, unchanged and **off**. `QuantumSkillsLoaded` in
  `Quantum.Simulation.Dotnet.csproj.include` turns it on. As in Unity, a module with an empty nested module then throws when
  its asset loads. Its test: `dotnet run -p:QuantumSkillsLoaded=true`; build normally afterwards.

## Cleanup (2026-12-24)

- The converter `tools/unity2godot` and the check scenes (`Arena/Checks/`, `SkillsTest/*Check`) are deleted, as the port is
  done. They are in git, last in commit `dbcc04d`. The scenes, materials and assets in `Arena/` are now edited by hand.
- Kept: the simulation tests in `Quantum.Dotnet/Quantum.Simulation.Dotnet.Tests` and the test level
  `Arena/Scenes/CharacterTest.tscn`.
- Quantum Starter's two samples (Platformer, Third Person Character) are deleted with everything only they used: the KCC addon,
  `MovementSystem`, `PlayerAvatar`, the component `Movement`, the input button `Sprint`, their tests and pictures. They are in
  git, last in commit `47353be`. From the starter, the project keeps the menus (`MainMenu/`, `Common/`) and the
  nickname rule. The menu font moved to `Common/Fonts/`.
- The Arena's component is still named `ArenaMovement`: renaming it back to Unity's `Movement` is possible now.
- The project is renamed from Quantum Starter to Quantum Skills (`QuantumSkills.csproj`, `QuantumSkills.sln`, assembly
  `QuantumSkills`), and the menus show a text title instead of the starter's logo.
- `SkillsTest/` (M2's level, with the simulated lag and bots for mispredictions) is deleted with its simulation code, the input
  button `Fire`, the component `PlayerLink` and `RuntimeConfig.DefaultPlayerAvatar`. Last in commit `47353be`.
