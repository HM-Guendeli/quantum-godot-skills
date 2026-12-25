# Quantum Skills for Godot

Photon's **Quantum Skills 3.1.0** addon and its Arena sample, ported from Unity to Godot 4.8 (.NET) with the Quantum Godot
addon. The Arena has 28 playable skills, with auras, projectiles, zones and stances, and plays offline or online.

| Folder | Content |
|---|---|
| `QuantumUser/Simulation/Skills/` | The addon's simulation: skills, auras, zones, projectiles. |
| `addons/quantum_skills/` | The addon's views and inspector (its `README.md` has the details). |
| `Arena/`, `QuantumUser/Simulation/Arena/` | The Arena sample: `Arena/Examples/` has one folder per skill. |
| `Common/`, `MainMenu/` | The main menu and the game menu, from Photon's Quantum Starter sample. |

## Open, build and play

1. Once per machine, from this folder, seed NuGet's package cache from the Godot download:
   `dotnet restore addons/quantum/Build/GodotPackages.csproj --source "<Godot folder>/GodotSharp/Tools/nupkgs"`
2. Open this folder in the Godot 4.8 .NET editor and build (or run `dotnet build QuantumSkills.csproj`).
3. Run the main scene `MainMenu/MainMenu.tscn` (F5) and open the Skills Arena. In its menu, choose a character, enter a
   nickname (and a room name, or leave it empty), then press Play Online or Play Offline.

Online play needs a Quantum 3 AppId: set `QUANTUM_APP_ID`, or the AppId in
`QuantumUser/Resources/QuantumServerSettings.tres`. Play Online joins the named room, or a random room of the game.

## Export

`export_presets.cfg` has presets for macOS, Windows and Linux. They write to `Export/`, which git ignores.

1. Once per Godot version, install the .NET export templates: Editor → Manage Export Templates. The first export for a
   platform also downloads its .NET runtime from NuGet.
2. Project → Export, choose a preset, Export Project. Or run `godot --headless --path . --export-release macOS`.

Before you publish a game, set your own bundle identifier in the macOS preset. It is signed ad hoc, so macOS warns
about it on other computers until you sign and notarize it. For online play, set the AppId in
`QuantumServerSettings.tres` before you export.

## Controls

| Input | Action |
|---|---|
| W, A, S, D, mouse, wheel | Move, look, zoom |
| Space | Jump |
| Right mouse button | Strafe |
| 1 to 0, left mouse button | Use a skill |
| Q, E | Stances |
| Escape | Cancels aiming or a cast, otherwise opens the menu |

Gamepads and touch work too. The skills management zone in the level is where a player replaces their skills.

## Command line

A level opened directly (F6 with the scene open) skips both menus and starts at once. From the command line, the
arguments after `--` do the same from the main scene (in the editor: Debug, Customize Run Instances, Main Run Args):

| Argument | Effect |
|---|---|
| `--demo=arena` | Skips the main menu and opens the Arena. |
| `--quantum-online`, `--quantum-room=<name>`, `--quantum-client-id=<id>`, `--quantum-local-players=<n>` | The addon's session arguments. Any of them also skips the main menu. |

For example, `godot --path . -- --quantum-online` plays online; two instances join the same room.

## Tests

`cd Quantum.Dotnet/Quantum.Simulation.Dotnet.Tests && dotnet run` runs the simulation tests. They use the baked Arena map, so
bake first: `godot --headless --editor --path . -- --quantum-bake`.

## Licenses

The Skills addon's license is `QuantumUser/Simulation/Skills/LICENSE.md`. The menu font Lilita One is under the SIL Open Font
License (`Common/Fonts/license.txt`).
