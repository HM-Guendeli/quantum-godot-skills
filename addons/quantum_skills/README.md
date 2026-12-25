# Quantum Skills views for Godot

The view side of the Quantum Skills addon 3.1.0, ported from Unity. The simulation side is in
`QuantumUser/Simulation/Skills/`. Namespace `Quantum.Addons.Skills`. The nodes are global classes and work without
enabling the plugin; the inspector needs it.

## Inspector

Enable the plugin (Project Settings → Plugins) to edit skill, aura, zone and projectile assets as in Unity:

- Conditions and actions fold under a description of what they do, with symbols and a warning for empty required fields.
  One is open at a time.
- The type of a module is a menu of names; "Apply Effect" has a submenu with the effects. Undo restores the old module.
- "Enable Ticking", "Enable Charges" and "Enable Groups" show and hide their fields; fields without effect are read-only
  or hidden; aura overrides have a checkbox.
- `?` next to a value opens its description. Hover it for a tooltip.
- In 3D, an entity with a `SkillProjectile` prototype shows its hit radius.
- A string field with `[ResourcePath("Texture2D")]` is a resource picker with a preview. It stores the `uid://`, so the
  file can be moved.
- A string field with `[AnimationName]` is a menu of the characters' animations, by library. List the character scenes in
  Project Settings → Quantum Skills → Inspector → Character Scenes; without any, it stays a text field.
- "Validate All Skills" on a skill or aura, or Project → Tools → Validate Quantum Skills, lists missing scenes, resources,
  animations, assets and required values in all skill, aura, projectile and zone assets. Unsaved changes of open assets
  count. Double-click a problem to open its asset.

It follows the attributes on the fields (`InspectorTooltip`, `EnableIf`, `VisibleIf`, `Required`, `Submenu`,
`SkillModuleName`, `ResourcePath`, `AnimationName`, ...), so your own modules get the same rows.

## Use

1. In an entity's view scene, add a `SkillsView` and an `AurasView` node next to the `QuantumEntityView`. They spawn at
   the view's `Target`, or at their `SpawnRoot`.
2. Make a scene per effect with `SkillViewObjectNode` (or `AuraViewObjectNode`) as the root script. Children subscribe
   to `Initialized` and `Deinitialized(reason, delay)` in `_Ready`.
3. In the skill or aura config, add a `ViewObjects` entry: `Scene` (`uid://` or `res://`) and the spawn settings.

An object without `AutoDespawn` must end itself with `Release()`, which returns it to its pool or frees it. One with `AttachToOwner` off becomes a child of the
`EntityViewManager`, in world space.

Scripts that react to skills subscribe to the C# events of the views (`SkillActivated`, `AuraAdded`, ...). Each call has
an `EEventPhase`: `Predicted`, then `Verified` or `Canceled`.

Add a `SkillsPreloader` node to a level to avoid a hitch at the first use of a skill, and to reuse objects:

- It loads the scenes of all skills and auras when the level opens, one per frame, and with `EntityViews` those of
  projectiles, zones and characters. A game with many more skills than a match uses calls
  `ViewObjectScenes.Preload(path)` for those it needs instead.
- With `Pooling`, it sets `SkillsView.Pool` and `AurasView.Pool` to a `ViewObjectPool`. A reused object gets
  `_EnterTree` and `Initialized` again, not `_Ready`, so its scripts must undo what they changed, for example in
  `_ExitTree`. Turn it off if yours do not. A pool of your own implements `IViewObjectPool`.

Without the node, scenes load on their first spawn, and objects are instantiated and freed. Scenes stay loaded until a
game is destroyed (`ViewObjectScenes`).

Prefer `uid://` paths: the file can then be moved or renamed. The inspector's pickers store them. A scene that was not
saved by the editor may have no UID yet, and is stored as `res://`; save it once in the editor and pick it again.

Export: a config names its scenes and icons in strings, which Godot does not see as dependencies. Keep the preset on
"Export all resources in the project", or list the files in it.
