namespace SkillsArena;

using System.Collections.Generic;
using System.Linq;
using Godot;
using Quantum;
using Starter;

/// <summary>
/// The choice of the character: a part of the Arena's <see cref="GameMenu"/>, shown while it can start a session. Sets
/// the avatar of the level's first player and remembers it for the next time. Main thread.
/// </summary>
public partial class MenuCharacters : Control {
  const string SettingsPath = "user://arena.cfg";

  List<MenuCharacter> _characters;
  GameMenu _menu;

  /// <summary>The number of the selected character.</summary>
  public int Selected { get; private set; }

  public override void _Ready() {
    _menu = (GameMenu)GetTree().GetFirstNodeInGroup(GameMenu.Group);
    _characters = GetChildren().OfType<MenuCharacter>().ToList();
    for (var i = 0; i < _characters.Count; ++i) {
      var number = i;
      _characters[i].Pressed += () => {
        Select(number);
        var settings = new ConfigFile();
        settings.SetValue("menu", "character", number);
        settings.Save(SettingsPath);
      };
    }
    var saved = new ConfigFile();
    Select(saved.Load(SettingsPath) == Error.Ok ? Mathf.Clamp(saved.GetValue("menu", "character", 0).AsInt32(), 0, _characters.Count - 1) : 0);
    Visible = false;
  }

  public override void _Process(double delta) {
    Visible = _menu.StartGroup.Visible;
  }

  internal void Select(int number) {
    Selected = number;
    for (var i = 0; i < _characters.Count; ++i) {
      _characters[i].SetSelected(i == number);
    }
    // A starter in the tree starts the session itself, with its own values.
    if (!_menu.Starter.IsInsideTree() && _menu.Starter.Players.Length > 0) {
      _menu.Starter.Players[0].PlayerAvatar = new AssetRef<EntityPrototype>(new AssetGuid(_characters[number].Prototype));
    }
  }
}
