#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using Godot;

    /// <summary>
    /// Inspector row that picks the type of a skill module: a menu with the display names of the module types, with a submenu for types marked with <see cref="SubmenuAttribute"/>.
    /// Undo restores the values of the replaced module.
    /// </summary>
    [Tool]
    public partial class SkillModuleProperty : EditorProperty
    {
        private const string NONE = "None";

        private readonly Button                    _button = new Button { ClipText = true, Alignment = HorizontalAlignment.Left };
        private readonly List<(Type, Type, bool)>  _items  = new List<(Type, Type, bool)>();

        private PopupMenu _menu;
        private Type      _baseType;

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillModuleProperty()
        {
            AddChild(_button);
            AddFocusable(_button);
            _button.Pressed += OpenMenu;
        }

        internal SkillModuleProperty(Type baseType) : this()
        {
            _baseType = baseType;
        }

        public override void _UpdateProperty()
        {
            _button.Text = SkillFieldPath.TryResolve(GetEditedObject(), GetEditedProperty(), out SkillFieldPath path) && path.Value != null
                ? SkillModuleUtility.GetModuleTypeDisplayName(path.Value.GetType())
                : NONE;
        }

        public override void _SetReadOnly(bool readOnly)
        {
            _button.Disabled = readOnly;
        }

        /// <summary>
        /// Returns the word for the kind of module a field takes.
        /// </summary>
        internal static string GetCategoryName(Type type)
        {
            if (typeof(SkillAction).IsAssignableFrom(type))
                return "Action";
            if (typeof(SkillCondition).IsAssignableFrom(type))
                return "Condition";
            if (typeof(SkillEffect).IsAssignableFrom(type))
                return "Effect";
            if (typeof(SkillTarget).IsAssignableFrom(type))
                return "Target";

            return "Module";
        }

        /// <summary>
        /// Builds the menu. Each item id is an index into the picked types.
        /// </summary>
        internal PopupMenu CreateMenu()
        {
            _items.Clear();
            _menu?.QueueFree();
            _menu = new PopupMenu();
            AddChild(_menu);

            SkillFieldPath.TryResolve(GetEditedObject(), GetEditedProperty(), out SkillFieldPath path);
            Type currentType = path.Value?.GetType();

            Dictionary<string, PopupMenu> submenus = new Dictionary<string, PopupMenu>();
            AddItem(_menu, NONE, null, null, false, currentType == null);

            foreach (Type type in GetModuleTypes(_baseType))
            {
                string[]  names = SkillModuleUtility.GetModuleTypeDisplayName(type).Split('/', StringSplitOptions.RemoveEmptyEntries);
                PopupMenu menu  = GetSubmenu(submenus, names, names.Length - 1);

                if (TryGetSubmenuField(type, out FieldInfo submenuField) == false)
                {
                    AddItem(menu, names[^1], type, null, false, type == currentType);
                    continue;
                }

                bool      isCurrent      = type == currentType;
                Type      currentSubType = isCurrent ? submenuField.GetValue(path.Value)?.GetType() : null;
                PopupMenu submenu        = GetSubmenu(submenus, names, names.Length);

                AddItem(submenu, NONE, type, null, true, isCurrent && currentSubType == null);
                submenu.AddSeparator();

                foreach (Type subType in GetModuleTypes(submenuField.FieldType))
                {
                    AddItem(submenu, SkillModuleUtility.GetModuleTypeDisplayName(subType), type, subType, true, isCurrent && currentSubType == subType);
                }
            }

            return _menu;
        }

        /// <summary>
        /// Sets the module type of a menu item.
        /// </summary>
        internal void Pick(long id)
        {
            (Type type, Type subType, bool hasSubModule) = _items[(int)id];

            GodotObject edited     = GetEditedObject();
            string      property   = GetEditedProperty();
            string      modulePath = property.Substring(0, property.Length - AssetPropertyCodec.TypeToken.Length);

            SkillFieldPath.TryResolve(edited, property, out SkillFieldPath path);

            bool   isSameType   = path.Value?.GetType() == type;
            string changedPath  = modulePath;
            string subTypePath  = null;

            if (hasSubModule && TryGetSubmenuField(type, out FieldInfo submenuField))
            {
                subTypePath = $"{modulePath}{submenuField.Name}/{AssetPropertyCodec.TypeToken}";

                if (isSameType)
                {
                    if (submenuField.GetValue(path.Value)?.GetType() == subType)
                        return;

                    // Only the nested module is replaced.
                    changedPath = $"{modulePath}{submenuField.Name}/";
                }
            }
            else if (isSameType)
            {
                return;
            }

            // The old values, the type of each module before its fields: the property list has this order.
            List<string> oldProperties = edited.GetPropertyList()
                .Where(info => (info["usage"].AsInt64() & (long)PropertyUsageFlags.Storage) != 0)
                .Select(info => info["name"].AsString())
                .Where(name => name.StartsWith(changedPath, StringComparison.Ordinal))
                .ToList();

            EditorUndoRedoManager undoRedo = EditorInterface.Singleton.GetEditorUndoRedo();
            undoRedo.CreateAction("Change Skill Module", UndoRedo.MergeMode.Disable, edited);

            if (changedPath == modulePath)
            {
                undoRedo.AddDoProperty(edited, property, type?.FullName ?? "");
            }
            if (subTypePath != null)
            {
                undoRedo.AddDoProperty(edited, subTypePath, subType?.FullName ?? "");
            }
            foreach (string name in oldProperties)
            {
                undoRedo.AddUndoProperty(edited, name, edited.Get(name));
            }

            undoRedo.CommitAction();
        }

        private void OpenMenu()
        {
            PopupMenu menu     = CreateMenu();
            Vector2   position = _button.GetScreenPosition() + new Vector2(0, _button.Size.Y);

            menu.Popup(new Rect2I((Vector2I)position, new Vector2I((int)_button.Size.X, 0)));
        }

        private void AddItem(PopupMenu menu, string text, Type type, Type subType, bool hasSubModule, bool isCurrent)
        {
            menu.AddRadioCheckItem(text, _items.Count);
            menu.SetItemChecked(menu.ItemCount - 1, isCurrent);
            _items.Add((type, subType, hasSubModule));

            if (menu.IsConnected(PopupMenu.SignalName.IdPressed, new Callable(this, MethodName.Pick)) == false)
            {
                menu.Connect(PopupMenu.SignalName.IdPressed, new Callable(this, MethodName.Pick));
            }
        }

        private PopupMenu GetSubmenu(Dictionary<string, PopupMenu> submenus, string[] names, int depth)
        {
            PopupMenu menu = _menu;
            string    path = "";

            for (int i = 0; i < depth; ++i)
            {
                path += names[i] + "/";

                if (submenus.TryGetValue(path, out PopupMenu submenu) == false)
                {
                    submenu = new PopupMenu();
                    menu.AddSubmenuNodeItem(names[i], submenu);
                    submenus.Add(path, submenu);
                }

                menu = submenu;
            }

            return menu;
        }

        private static bool TryGetSubmenuField(Type type, out FieldInfo submenuField)
        {
            SubmenuAttribute submenu = type?.GetCustomAttribute<SubmenuAttribute>(false);

            submenuField = submenu != null ? SkillFieldPath.FindField(type, submenu.FieldName) : null;
            return submenuField != null && typeof(SkillModule).IsAssignableFrom(submenuField.FieldType);
        }

        private static IEnumerable<Type> GetModuleTypes(Type baseType)
        {
            return AssetPropertyCodec.TypeTable.GetConcreteTypes(baseType).Where(type => type.IsGenericType == false).OrderBy(type => type.Name, StringComparer.Ordinal);
        }
    }
}
#endif
