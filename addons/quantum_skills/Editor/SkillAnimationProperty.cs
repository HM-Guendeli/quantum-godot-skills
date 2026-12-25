#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Godot;

    /// <summary>
    /// Inspector row of a string field with an <see cref="AnimationNameAttribute"/>: a menu of the animations of the characters, by library.
    /// </summary>
    [Tool]
    public partial class SkillAnimationProperty : EditorProperty
    {
        private const string NONE = "None";

        private readonly Button       _button = new Button { ClipText = true, Alignment = HorizontalAlignment.Left };
        private readonly List<string> _items  = new List<string>();

        private PopupMenu _menu;

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillAnimationProperty()
        {
            AddChild(_button);
            AddFocusable(_button);
            _button.Pressed += OpenMenu;
        }

        public override void _UpdateProperty()
        {
            string   name    = GetEditedObject().Get(GetEditedProperty()).AsString();
            string[] missing = name.Length > 0 ? SkillAnimations.GetCharactersWithout(name).Select(character => character.Name).ToArray() : Array.Empty<string>();

            _button.Text        = name.Length == 0 ? NONE : missing.Length > 0 ? "⚠ " + name : name;
            _button.TooltipText = missing.Length > 0 ? $"Not an animation of {string.Join(", ", missing)}" : name;
        }

        public override void _SetReadOnly(bool readOnly)
        {
            _button.Disabled = readOnly;
        }

        /// <summary>
        /// Builds the menu, with a submenu for each library. Each item id is an index into the names.
        /// </summary>
        internal PopupMenu CreateMenu()
        {
            _items.Clear();
            _menu?.QueueFree();
            _menu = new PopupMenu();
            AddChild(_menu);

            string current = GetEditedObject().Get(GetEditedProperty()).AsString();
            AddItem(_menu, "", current);
            _menu.AddSeparator();

            foreach (IGrouping<string, SortedSet<string>> library in SkillAnimations.Characters.SelectMany(character => character.Libraries).GroupBy(library => library.Key, library => library.Value).OrderBy(library => library.Key, StringComparer.Ordinal))
            {
                string[]  names = library.SelectMany(name => name).Distinct().OrderBy(name => name, StringComparer.Ordinal).ToArray();
                PopupMenu menu  = _menu;

                if (names.Length == 0)
                    continue;

                if (library.Key.Length > 0)
                {
                    menu = new PopupMenu();
                    _menu.AddSubmenuNodeItem(library.Key, menu);
                }

                foreach (string name in names)
                {
                    AddItem(menu, name, current);
                }
            }

            return _menu;
        }

        /// <summary>
        /// Sets the animation of a menu item.
        /// </summary>
        internal void Pick(long id)
        {
            EmitChanged(GetEditedProperty(), _items[(int)id]);
        }

        private void OpenMenu()
        {
            PopupMenu menu     = CreateMenu();
            Vector2   position = _button.GetScreenPosition() + new Vector2(0, _button.Size.Y);

            menu.Popup(new Rect2I((Vector2I)position, new Vector2I((int)_button.Size.X, 0)));
        }

        private void AddItem(PopupMenu menu, string name, string current)
        {
            menu.AddRadioCheckItem(name.Length > 0 ? name : NONE, _items.Count);
            menu.SetItemChecked(menu.ItemCount - 1, name == current);
            _items.Add(name);

            Callable pick = new Callable(this, MethodName.Pick);
            if (menu.IsConnected(PopupMenu.SignalName.IdPressed, pick) == false)
            {
                menu.Connect(PopupMenu.SignalName.IdPressed, pick);
            }
        }
    }
}
#endif
