# unity2godot

Converts the Quantum assets of the Unity Skills sample (`com.photonengine.quantum-skills`, `Samples~/Arena`) to this
project. Run it in this folder:

```
dotnet run -- <com.photonengine.quantum-skills>/Samples~/Arena [<Godot project folder>] [--force[=<text>]]
```

Then build the game and bake: `godot --headless --editor --path . -- --quantum-bake`. The exit code is 0 when everything
was converted. Files go to `res://Arena/`, in the same folders as in Unity.

| Unity | Godot |
|---|---|
| Quantum assets (`.asset`) | `.tres` with the **same GUID** |
| `ArenaSessionConfig` | a `QuantumSessionConfig` `.tres` |
| entity prefabs (`.qprototype` + `.prefab`) | entity prototype scenes without visuals; the GUID is the one Unity's assets refer to |
| `Scenes/Arena.unity` | `Scenes/Arena.tscn`: same names, parents and transforms, plus the session, menu and sky (class `Level`) |
| the dungeon prefabs in that scene | scenes with the FBX, its material and a `StaticBody3D` for the Quantum colliders |
| effect prefabs (`*-VFX*.prefab`) | scenes; particle systems become `VfxParticles` nodes (class `VfxScene`) |
| UI prefabs, `Textures/UI`, icons, avatars | scenes and textures in the same folders (class `UiScene`); of `MenuUI` only the characters |
| effect materials, `.anim` clips, `Models/VFX/*.asset` | `ShaderMaterial` `.tres`, `Animation` `.tres` with bezier tracks, `.obj` |
| textures of the effects | copies, with import settings |
| `ArenaMap.asset` and `_mesh` | not converted: the level bakes them. Read for the collision meshes, which the scene does not contain |
| `*-ReadMe.asset` | `.md` |
| every `.meta` | a line in `guid-map.tsv`: GUID, Unity path, and the path the converted file has or will have |

- **`.tres` and `.md` files are overwritten**, so a rerun discards changes made to them in Godot. Existing `.tscn` files,
  materials and import settings are kept, because they are edited by hand. `--force` overwrites all of those,
  **including the characters' models**; `--force=Scenes/Arena.tscn` only the files whose path contains the text.
- Positions and rotations are copied number by number. Unity mirrors FBX models on x and Godot does not, so the models are
  placed with scale x = -1.
- Values are written by C# type, by reflection on the simulation assembly. An unknown YAML field, a wrong value type, a
  `[SerializeReference]` object used twice (the codec stores by value) or an unresolved reference is an error.
- `ViewObjects` entries become a scene path plus the settings of the prefab's `SkillViewObject` / `AuraViewObject`.
  Icons become paths, animation clips become clip names.
- An effect component, module or shader property that the converter does not know is an error, not a silent gap. To convert the
  effects again: `--force=-VFX --force=/VFX-`. This discards changes made to them in Godot.
- `EntityScene.PrototypeGuids` lists the prototype GUIDs, which Unity derives on import and stores only where they are used.

Checks: `Arena/Checks/ArenaAssetsCheck.tscn` (Godot loads every value as written) and the `ArenaTests` in
`Quantum.Dotnet/Quantum.Simulation.Dotnet.Tests/Arena/` (the simulation runs on the converted files).
