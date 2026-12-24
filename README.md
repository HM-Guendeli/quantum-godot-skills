# Quantum Starter demo

Photon's Quantum Starter sample, ported to Godot with the Quantum Godot addon. It has a main menu, a game menu and two
games: the 3D Platformer and the Third Person Character. Both play offline or online with other players. The
Platformer's art is Kenney's Starter Kit 3D Platformer (MIT License, `Platformer/3rdParty/`); the menus use the
sample's own UI images. The Third Person Character shows its colliders and a capsule in place of art.

## Open, build and play

1. Once per machine, from this folder, seed NuGet's package cache from the Godot download:
   `dotnet restore addons/quantum/Build/GodotPackages.csproj --source "<Godot folder>/GodotSharp/Tools/nupkgs"`
2. Open this folder in the Godot 4.7.2 .NET editor and build (or run `dotnet build QuantumStarter.csproj`).
3. Run the main scene `MainMenu/MainMenu.tscn` (F5) and pick a game. In its menu, enter a nickname (and a room name,
   or leave it empty), then press Play Online or Play Offline.

Online play needs a Quantum 3 AppId: set `QUANTUM_APP_ID`, or the AppId in
`QuantumUser/Resources/QuantumServerSettings.tres` (the guide's `online.md`). Play Online joins the named room, or a
random room of the same game.

## Controls and rules

W, A, S, D move, the mouse looks, Space jumps, Shift sprints. Esc, Enter or the button in the top left corner opens
the menu and frees the mouse. Disconnect ends the session and shows the game's menu again; Back to Menu returns to the
main menu.

In the Platformer, collect 10 coins, then run to the flag at the top: the first player there wins the round, and a new
round starts 3.5 s later. Falling platforms drop a quarter second after a player lands on them and come back a second
later. Coins come back 6 s after they are collected. A fall below the level respawns the player.

## Other players' data

Online, each player's machine sends its chosen avatar and its nickname to the others, so the demo checks them. A
player's avatar is used only when it is a character of the game: an entity prototype with a `Transform3D`, a `KCC` and
`Movement`, and in the Platformer also `PlatformerPlayer`. Any other choice (a missing prototype, another asset, a
prototype without these components) plays as the level's default avatar, the `RuntimeConfig/DefaultPlayerAvatar` of the
level's `SessionStarter`; every client decides the same. Every nickname shown, the player's own and the others', is cut
to 20 characters. The rules are in `QuantumUser/Simulation/Common/` (`PlayerAvatar.cs`, `RuntimePlayer.Common.cs`);
their tests are in `Quantum.Dotnet/Quantum.Simulation.Dotnet.Tests/Starter/` (run them with `dotnet run` in
`Quantum.Dotnet/Quantum.Simulation.Dotnet.Tests/`).

## Command line

A level opened directly (F6 with the scene open) skips both menus and starts at once. From the command line, the
arguments after `--` do the same from the main scene (in the editor: Debug, Customize Run Instances, Main Run Args):

| Argument | Effect |
|---|---|
| `--demo=platformer`, `--demo=tpc`, `--demo=arena` | Skips the main menu and opens that game. |
| `--quantum-online`, `--quantum-room=<name>`, `--quantum-client-id=<id>`, `--quantum-local-players=<n>` | The addon's session arguments (the guide's `testing-online.md`). Any of them also skips the main menu, with the Platformer when `--demo` is not given. |

For example, `godot --path . -- --demo=tpc --quantum-online` plays the Third Person Character online; two instances
join the same room.
