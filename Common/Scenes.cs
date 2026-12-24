namespace Starter {
  using System;
  using System.Collections.Generic;
  using Godot;

  /// <summary>
  /// The demo's scenes and how one replaces another (the Unity sample's <c>SceneManager.LoadScene</c>): the main menu
  /// and the ported games' levels. A scene replaces the node of the current one in its parent, and becomes the tree's
  /// current scene when the old one was, so a scene that runs inside another (the check's level driver) keeps working.
  /// A level opened from a menu starts its session from its <see cref="GameMenu"/>; opened directly, its
  /// <see cref="Quantum.QuantumSessionStarter"/> starts it, as when the level runs by itself. Main thread.
  /// </summary>
  public static class Scenes {
    /// <summary>The main menu, the project's main scene.</summary>
    public const string MainMenu = "res://MainMenu/MainMenu.tscn";

    /// <summary>The game of <see cref="Games"/> that starts when the command line asks for a game without naming one.</summary>
    public const string DefaultGame = "platformer";

    /// <summary>The ported games by their command line name (<see cref="Starter.MainMenu.GameArgument"/>): their level scenes.</summary>
    public static readonly IReadOnlyDictionary<string, string> Games = new Dictionary<string, string>(StringComparer.Ordinal) {
      [DefaultGame] = "res://Platformer/Platformer.tscn",
      ["tpc"] = "res://ThirdPersonCharacter/ThirdPersonCharacter.tscn",
      ["arena"] = "res://Arena/Scenes/Arena.tscn",
    };

    /// <summary>The node of a level's game menu, a child of the level's root.</summary>
    const string GameMenuNode = "GameMenu";

    /// <summary>Replaces <paramref name="current"/> with the main menu at the end of the frame.</summary>
    public static void OpenMainMenu(Node current) {
      Replace(current, GD.Load<PackedScene>(MainMenu).Instantiate());
    }

    /// <summary>
    /// Replaces <paramref name="current"/> with the level <paramref name="scene"/> at the end of the frame. With
    /// <paramref name="fromMenu"/> its game menu starts the session (<see cref="GameMenu.TakeOverSessionStart"/>);
    /// otherwise its session starter does, with the command line's <c>--quantum-*</c> arguments.
    /// </summary>
    /// <exception cref="InvalidOperationException">With <paramref name="fromMenu"/>, the level has no game menu.</exception>
    public static void OpenLevel(Node current, string scene, bool fromMenu) {
      var level = GD.Load<PackedScene>(scene).Instantiate();
      if (fromMenu) {
        var menu = level.GetNodeOrNull<GameMenu>(GameMenuNode);
        if (menu == null) {
          level.Free();
          throw new InvalidOperationException($"The level {scene} has no {nameof(GameMenu)} node '{GameMenuNode}'.");
        }
        menu.TakeOverSessionStart();
      }
      Replace(current, level);
    }

    /// <summary>
    /// Puts <paramref name="next"/> in the place of <paramref name="current"/>, deferred: a button's signal may call it,
    /// and the old scene leaves the tree (shutting down what it started) before the new one enters.
    /// </summary>
    static void Replace(Node current, Node next) {
      Callable.From(() => {
        var tree = current.GetTree();
        var parent = current.GetParent();
        var index = current.GetIndex();
        var wasCurrentScene = tree.CurrentScene == current;
        parent.RemoveChild(current);
        current.QueueFree();
        parent.AddChild(next);
        parent.MoveChild(next, index);
        if (wasCurrentScene) {
          tree.CurrentScene = next;
        }
      }).CallDeferred();
    }
  }
}
