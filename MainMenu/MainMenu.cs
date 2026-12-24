namespace Starter {
  using System;
  using System.Collections.Generic;
  using Godot;
  using Quantum;

  /// <summary>
  /// The demo's main menu (the Unity sample's <c>UIMainMenu</c>): one card per ported game opens its level, whose
  /// <see cref="GameMenu"/> then starts the session; the exit button quits (hidden on the web, as in the sample).
  /// <para>
  /// The command line skips the menu: <c>--demo=&lt;game&gt;</c> (<see cref="GameArgument"/>, a name of
  /// <see cref="Scenes.Games"/>) or any <c>--quantum-*</c> argument opens the game (<see cref="Scenes.DefaultGame"/>
  /// when none is named) directly, and its <see cref="QuantumSessionStarter"/> starts the session with the
  /// <c>--quantum-*</c> arguments, as when the level runs by itself. <c>--demo</c> is not a <c>--quantum-</c> argument:
  /// that prefix is the addon's, whose parser rejects names it does not know (<see cref="QuantumCommandLine"/>). An
  /// invalid <c>--demo</c> is an error that names it, and the menu stays. Only the first main menu of the process reads
  /// the command line: Back to Menu then shows the menu.
  /// </para>
  /// Main thread.
  /// </summary>
  public partial class MainMenu : Node {
    /// <summary>The command line argument that picks the game: <c>--demo=platformer</c>, <c>--demo=tpc</c> or <c>--demo=arena</c>.</summary>
    public const string GameArgument = "--demo";

    /// <summary>Quits the game; hidden on the web.</summary>
    [Export] public Control ExitButton;

    /// <summary>Whether a main menu of this process read the command line already.</summary>
    static bool _commandLineRead;

    public override void _Ready() {
      Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible;
      if (OS.HasFeature("web")) {
        ExitButton.Visible = false;
      }
      if (_commandLineRead) {
        return;
      }
      _commandLineRead = true;
      string game;
      try {
        game = ChosenGame(OS.GetCmdlineUserArgs());
      } catch (ArgumentException e) {
        GD.PushError(e.Message);
        return;
      }
      if (game != null) {
        Scenes.OpenLevel(this, Scenes.Games[game], fromMenu: false);
      }
    }

    /// <summary>Opens a game's level from the menu. Connected to the game cards with their name.</summary>
    public void Open(string game) {
      Scenes.OpenLevel(this, Scenes.Games[game], fromMenu: true);
    }

    /// <summary>Quits the game. Connected to the exit button.</summary>
    public void Quit() {
      GetTree().Quit();
    }

    /// <summary>
    /// The game the command line opens directly: the <see cref="GameArgument"/>'s, else <see cref="Scenes.DefaultGame"/>
    /// when a <c>--quantum-*</c> argument is given, else <see langword="null"/> (the menu shows). Other arguments are
    /// not this menu's and are ignored.
    /// </summary>
    /// <exception cref="ArgumentException"><see cref="GameArgument"/> is given twice, or does not name a game.</exception>
    public static string ChosenGame(IReadOnlyList<string> arguments) {
      string game = null;
      var quantum = false;
      foreach (var argument in arguments) {
        if (argument.StartsWith(QuantumCommandLine.Prefix, StringComparison.Ordinal)) {
          quantum = true;
          continue;
        }
        if (argument != GameArgument && !argument.StartsWith(GameArgument + "=", StringComparison.Ordinal)) {
          continue;
        }
        if (game != null) {
          throw new ArgumentException($"{GameArgument} is given more than once.");
        }
        var value = argument.Length > GameArgument.Length ? argument.Substring(GameArgument.Length + 1) : "";
        if (!Scenes.Games.ContainsKey(value)) {
          throw new ArgumentException($"{GameArgument}={Quote(value)} is not a game of this demo: {GameArgument}=<{string.Join("|", Scenes.Games.Keys)}>.");
        }
        game = value;
      }
      return game ?? (quantum ? Scenes.DefaultGame : null);
    }

    /// <summary>A value for an error message: quoted, at most 32 characters, control characters escaped.</summary>
    static string Quote(string value) {
      var shown = value.Length > 32 ? value.Substring(0, 32) + "..." : value;
      var quoted = new System.Text.StringBuilder("'");
      foreach (var c in shown) {
        quoted.Append(char.IsControl(c) ? $"\\u{(int)c:x4}" : c.ToString());
      }
      return quoted.Append('\'').ToString();
    }
  }
}
