#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using Godot;

    /// <summary>
    /// Keeps the rows of <see cref="SkillsInspectorPlugin"/> up to date without rebuilding the inspector: conditional fields, module headers with their folding, and expanded tooltips.
    /// Only one module of an array and one tooltip are open at a time. Main thread.
    /// </summary>
    internal static class SkillInspectorRows
    {
        private static readonly List<Field>               _fields      = new List<Field>();
        private static readonly List<Override>            _overrides   = new List<Override>();
        private static readonly List<SkillModuleHeader>   _headers     = new List<SkillModuleHeader>();
        private static readonly List<SkillTooltipBox>     _boxes       = new List<SkillTooltipBox>();
        private static readonly Dictionary<string, int>   _openModules = new Dictionary<string, int>();
        private static readonly Dictionary<string, int[]> _seenModules = new Dictionary<string, int[]>();

        private static string _openTooltip;

        /// <summary>
        /// Returns the key of a property for the folding and tooltip state.
        /// </summary>
        public static string GetKey(GodotObject edited, string path)
        {
            return edited.GetInstanceId() + ":" + path;
        }

        /// <summary>Adds a row that is shown and enabled by the attributes of its field.</summary>
        public static void AddField(EditorProperty editor, GodotObject edited, string path)
        {
            _fields.Add(new Field { Editor = editor, Edited = edited, Path = path });
        }

        /// <summary>Adds the toggle of a value that overrides another one. The value is read-only while it is off.</summary>
        public static void AddOverride(EditorProperty editor, CheckBox checkBox, GodotObject edited, string togglePath)
        {
            _overrides.Add(new Override { Editor = editor, CheckBox = checkBox, Edited = edited, TogglePath = togglePath });
        }

        /// <summary>Adds a module header.</summary>
        public static void AddHeader(SkillModuleHeader header)
        {
            _headers.Add(header);
        }

        /// <summary>Adds a tooltip box.</summary>
        public static void AddBox(SkillTooltipBox box)
        {
            _boxes.Add(box);
        }

        /// <summary>Opens a tooltip and closes the open one, or closes it if it is open.</summary>
        public static void ToggleTooltip(string key)
        {
            _openTooltip = _openTooltip == key ? null : key;
            Refresh();
        }

        /// <summary>Opens a module and closes the open one of the same array, or closes it if it is open.</summary>
        public static void ToggleModule(string arrayKey, int index)
        {
            _openModules[arrayKey] = _openModules.GetValueOrDefault(arrayKey, -1) == index ? -1 : index;
            Refresh();
        }

        /// <summary>Forgets all rows.</summary>
        public static void Clear()
        {
            _fields.Clear();
            _overrides.Clear();
            _headers.Clear();
            _boxes.Clear();
        }

        /// <summary>
        /// Applies the current values to all rows.
        /// </summary>
        public static void Refresh()
        {
            _fields.RemoveAll(field => IsAlive(field.Editor) == false || GodotObject.IsInstanceValid(field.Edited) == false);
            _overrides.RemoveAll(toggle => IsAlive(toggle.Editor) == false || GodotObject.IsInstanceValid(toggle.Edited) == false);
            _headers.RemoveAll(header => IsAlive(header) == false || GodotObject.IsInstanceValid(header.Edited) == false);
            _boxes.RemoveAll(box => IsAlive(box) == false || IsAlive(box.Editor) == false);

            foreach (Field field in _fields)
            {
                field.Editor.Visible = true;
            }

            foreach (SkillModuleHeader header in _headers)
            {
                OpenNewModule(header);
                UnfoldArray(header);

                bool isOpen = _openModules.GetValueOrDefault(header.ArrayKey, -1) == header.ElementIndex;
                header.Refresh(isOpen);

                foreach (Control row in header.GetParent().GetChildren().OfType<Control>().Where(row => row.GetIndex() > header.GetIndex()))
                {
                    row.Visible = isOpen;
                }
            }

            foreach (Field field in _fields)
            {
                if (SkillFieldPath.TryResolve(field.Edited, field.Path, out SkillFieldPath path) == false)
                    continue;

                field.WasReadOnly   ??= field.Editor.ReadOnly;
                field.Editor.Visible  = field.Editor.Visible && path.IsVisible();
                field.Editor.ReadOnly = field.WasReadOnly.Value || path.IsEnabled() == false;
            }

            foreach (Override toggle in _overrides)
            {
                bool isOn = toggle.Edited.Get(toggle.TogglePath).AsBool();

                toggle.WasReadOnly   ??= toggle.Editor.ReadOnly;
                toggle.Editor.ReadOnly = toggle.WasReadOnly.Value || isOn == false;
                toggle.CheckBox.SetPressedNoSignal(isOn);
            }

            foreach (SkillTooltipBox box in _boxes)
            {
                box.Visible = box.Key == _openTooltip && box.Editor.Visible;
            }
        }

        /// <summary>
        /// Opens the module that was added to an array since the last call.
        /// </summary>
        private static void OpenNewModule(SkillModuleHeader header)
        {
            if (header.ElementIndex != 0 || SkillFieldPath.TryResolve(header.Edited, header.Path, out SkillFieldPath path) == false || path.Field.GetValue(path.Owner) is not IList modules)
                return;

            int[] current = modules.Cast<object>().Select(RuntimeHelpers.GetHashCode).ToArray();

            if (_seenModules.TryGetValue(header.ArrayKey, out int[] seen) == false)
            {
                // The first module of an array that was empty has no type yet.
                if (modules.Count == 1 && modules[0] == null)
                {
                    _openModules[header.ArrayKey] = 0;
                }
            }
            else if (current.Length > seen.Length)
            {
                int index = 0;
                while (index < seen.Length && current[index] == seen[index])
                {
                    ++index;
                }

                _openModules[header.ArrayKey] = index;
            }

            _seenModules[header.ArrayKey] = current;
        }

        /// <summary>
        /// Unfolds the array of a new header. Godot shows an array as a folded section inside another one with the same name.
        /// </summary>
        private static void UnfoldArray(SkillModuleHeader header)
        {
            if (header.ElementIndex != 0 || header.IsArrayUnfolded)
                return;

            header.IsArrayUnfolded = true;

            Node parent = header.GetParent();
            while (parent != null && parent.GetClass() != "EditorInspectorArray")
            {
                parent = parent.GetParent();
            }

            parent?.Call("unfold");
        }

        private static bool IsAlive(Node node)
        {
            return GodotObject.IsInstanceValid(node) && node.IsInsideTree() && node.IsQueuedForDeletion() == false;
        }

        private sealed class Field
        {
            public EditorProperty Editor;
            public GodotObject    Edited;
            public string         Path;
            public bool?          WasReadOnly;
        }

        private sealed class Override
        {
            public EditorProperty Editor;
            public CheckBox       CheckBox;
            public GodotObject    Edited;
            public string         TogglePath;
            public bool?          WasReadOnly;
        }
    }

    /// <summary>
    /// Header of a module in an array: folds its fields and shows its description, with symbols and warnings on the right.
    /// </summary>
    [Tool]
    public partial class SkillModuleHeader : HBoxContainer
    {
        private static readonly Color _warningColor = new Color(1.0f, 0.8431373f, 0.0f);

        private readonly Button                _button  = new Button { Flat = true, ClipText = true, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        private readonly HBoxContainer         _symbols = new HBoxContainer();
        private readonly List<SkillModuleInfo> _info    = new List<SkillModuleInfo>();

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillModuleHeader()
        {
            AddChild(_button);
            AddChild(_symbols);
            _button.Pressed += OnPressed;
        }

        internal SkillModuleHeader(GodotObject edited, string path, string arrayPath, int index) : this()
        {
            Edited       = edited;
            Path         = path;
            ArrayKey     = SkillInspectorRows.GetKey(edited, arrayPath);
            ElementIndex = index;
        }

        internal GodotObject Edited       { get; }
        internal string      Path         { get; }
        internal string      ArrayKey     { get; }
        internal int         ElementIndex { get; }
        internal bool        IsArrayUnfolded { get; set; }
        internal string      Text         => _button.Text;
        internal string      Symbols      => string.Concat(_info.Select(info => info.Symbol));

        internal void Refresh(bool isOpen)
        {
            SkillFieldPath.TryResolve(Edited, Path, out SkillFieldPath path);
            SkillModule module = path.Value as SkillModule;

            _button.Text = module != null ? SkillModuleUtility.GetModuleDescription(module) : "⚠ Missing";
            _button.Icon = GetThemeIcon(isOpen ? "GuiTreeArrowDown" : "GuiTreeArrowRight", "EditorIcons");
            _button.AddThemeFontOverride("font", GetThemeFont("bold", "EditorFonts"));

            foreach (string color in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            {
                if (module != null)
                {
                    _button.RemoveThemeColorOverride(color);
                }
                else
                {
                    _button.AddThemeColorOverride(color, _warningColor);
                }
            }

            foreach (Node symbol in _symbols.GetChildren())
            {
                _symbols.RemoveChild(symbol);
                symbol.QueueFree();
            }

            _info.Clear();
            SkillModuleEditorUtility.GetModuleInfo(module, _info);

            foreach (SkillModuleInfo info in _info.Where(info => string.IsNullOrEmpty(info.Symbol) == false))
            {
                Label label = new Label { Text = info.Symbol, TooltipText = info.Tooltip, MouseFilter = MouseFilterEnum.Stop };
                label.AddThemeColorOverride("font_color", Color.Color8(info.Color.R, info.Color.G, info.Color.B, info.Color.A));
                _symbols.AddChild(label);
            }
        }

        private void OnPressed()
        {
            if (ArrayKey != null)
            {
                SkillInspectorRows.ToggleModule(ArrayKey, ElementIndex);
            }
        }
    }

    /// <summary>
    /// Box with the text of a tooltip under its field.
    /// </summary>
    [Tool]
    public partial class SkillTooltipBox : PanelContainer
    {
        private readonly RichTextLabel _label = new RichTextLabel { BbcodeEnabled = true, FitContent = true, AutowrapMode = TextServer.AutowrapMode.WordSmart, SelectionEnabled = true };

        private readonly string _tooltip;

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillTooltipBox()
        {
            AddChild(_label);
        }

        internal SkillTooltipBox(EditorProperty editor, string key, string tooltip) : this()
        {
            Editor   = editor;
            Key      = key;
            _tooltip = tooltip;
        }

        internal EditorProperty Editor { get; }
        internal string         Key    { get; }
        internal string         Text   => _label.GetParsedText();

        public override void _Ready()
        {
            if (_tooltip != null)
            {
                _label.Text = SkillTooltips.ToBBCode(_tooltip, GetThemeColor("accent_color", "Editor"));
            }
        }
    }
}
#endif
