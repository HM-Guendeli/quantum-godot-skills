#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Linq;
    using System.Reflection;
    using Godot;

    /// <summary>
    /// Inspector of skill assets and components, after the property drawers of the Unity addon: the module picker, field toggles, conditional fields, overrides, skill groups and tooltips.
    /// It reads the same attributes of the simulation fields. Properties without them keep their editor.
    /// </summary>
    [Tool]
    public partial class SkillsInspectorPlugin : EditorInspectorPlugin
    {
        private static string _groupHint;

        private bool _isCreatingEditor;

        public override bool _CanHandle(GodotObject edited)
        {
            return edited is QuantumAsset or QuantumComponentList;
        }

        public override void _ParseBegin(GodotObject edited)
        {
            if (edited is QuantumAsset { Object: SkillConfig or AuraConfig or SkillProjectileConfig or SkillZoneConfig } asset)
            {
                HBoxContainer box = new HBoxContainer();

                Button usages = new Button { Text = "Find Usages", TooltipText = "Lists the skills and other files that use this asset.", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                usages.Pressed += () => QuantumSkillsEditorPlugin.OpenUsages(asset.ResourcePath);
                box.AddChild(usages);

                Button validate = new Button { Text = "Validate All Skills", TooltipText = "Finds missing scenes, icons, animations, assets and required values in all skills, auras, projectiles and zones.", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                validate.Pressed += QuantumSkillsEditorPlugin.OpenValidation;
                box.AddChild(validate);

                AddCustomControl(box);
            }
        }

        public override void _ParseEnd(GodotObject edited)
        {
            // The inspector sets its own state on the new rows after this call.
            CallDeferred(MethodName.Refresh);
        }

        /// <summary>
        /// Applies the current values to the rows.
        /// </summary>
        public void Refresh()
        {
            SkillInspectorRows.Refresh();
        }

        public override bool _ParseProperty(GodotObject edited, Variant.Type type, string name, PropertyHint hint, string hintString, PropertyUsageFlags usage, bool wide)
        {
            if (_isCreatingEditor || SkillFieldPath.TryResolve(edited, name, out SkillFieldPath path) == false)
                return false;

            if (path.IsType)
                return typeof(SkillModule).IsAssignableFrom(path.DeclaredType) && AddModule(edited, name, path);

            FieldInfo field = path.Field;
            if (IsOverrideToggle(path.Owner.GetType(), field))
                return true;

            bool   isComponentType = path.Owner is ComponentTypeRef;
            string tooltip = SkillTooltips.Get(field) ?? GetParentTooltip(edited, name, path);
            string label   = "";

            SkillFieldsToggle toggle   = SkillFieldsToggle.Get(field);
            OverridePropertyAttribute overrideProperty = field.GetCustomAttribute<OverridePropertyAttribute>();
            bool isConditional = toggle != null || field.IsDefined(typeof(EnableIfAttribute)) || field.IsDefined(typeof(VisibleIfAttribute));

            EditorProperty custom = null;
            if (field.GetCustomAttribute<ResourcePathAttribute>() is ResourcePathAttribute resourcePath)
            {
                custom = new SkillResourcePathProperty(resourcePath.Type);
            }
            else if (field.IsDefined(typeof(AnimationNameAttribute)) && SkillAnimations.Characters.Count > 0)
            {
                custom = new SkillAnimationProperty();
            }

            bool isTextArea = field.FieldType == typeof(string) && field.IsDefined(typeof(TextAreaAttribute));

            if (custom == null && tooltip == null && isConditional == false && overrideProperty == null && isComponentType == false && isTextArea == false && field.IsDefined(typeof(SkillGroupAttribute)) == false)
                return false;

            if (field.IsDefined(typeof(SkillGroupAttribute)) && GetGroupHint(toggle == null) is string groupHint)
            {
                hint       = PropertyHint.Enum;
                hintString = groupHint;
            }
            else if (isComponentType)
            {
                hint       = PropertyHint.Enum;
                hintString = GetComponentHint();
                label      = "Type";
            }
            else if (IsViewObjectScene(field))
            {
                hint       = PropertyHint.File;
                hintString = "*.tscn,*.scn";
            }
            else if (isTextArea)
            {
                hint = PropertyHint.MultilineText;
            }

            if (field.IsDefined(typeof(GlobalCooldownLabelAttribute)))
            {
                label = FormattableString.Invariant($"{name.Substring(name.LastIndexOf('/') + 1).Capitalize()} ({SkillConfig.GetDefaultGlobalCooldown().AsFloat:0.##}s)");
            }

            // Before any row is added: Godot takes the editor from the rows of the plugins, and this one adds none meanwhile.
            _isCreatingEditor = true;
            EditorProperty editor = custom ?? EditorInspector.InstantiatePropertyEditor(edited, type, name, hint, hintString, (uint)usage, wide);
            _isCreatingEditor = false;

            if (editor == null)
                return false;

            if (toggle != null && toggle.ControlField == field.Name)
            {
                AddRow(name, new SkillFieldsToggleProperty(toggle), toggle.Label, SkillInspectorRows.GetKey(edited, name + ":Toggle"), toggle.Tooltip);
            }

            if (overrideProperty != null)
            {
                AddOverrideToggle(editor, edited, name.Substring(0, name.Length - field.Name.Length) + overrideProperty.OverrideField);
            }

            if (isConditional)
            {
                SkillInspectorRows.AddField(editor, edited, name);
            }

            AddRow(name, editor, label, SkillInspectorRows.GetKey(edited, name), tooltip);
            return true;
        }

        /// <summary>
        /// Returns if a field is the scene of a view object.
        /// </summary>
        internal static bool IsViewObjectScene(FieldInfo field)
        {
            return field.Name == nameof(SkillViewObject.Scene) && (field.DeclaringType == typeof(SkillViewObject) || field.DeclaringType == typeof(AuraViewObject));
        }

        private bool AddModule(GodotObject edited, string name, SkillFieldPath path)
        {
            // Modules of the root object's arrays fold, nested ones are shown in the section of their field.
            if (path.Index >= 0 && name.Count(character => character == '/') == 2)
            {
                SkillModuleHeader header = new SkillModuleHeader(edited, name, path.Field.Name, path.Index);
                AddCustomControl(header);
                SkillInspectorRows.AddHeader(header);
            }

            Type   declaredType = path.DeclaredType;
            string category     = SkillModuleProperty.GetCategoryName(declaredType);
            string typeTooltip  = path.Value != null ? SkillTooltips.Get(path.Value.GetType()) : $"Select the type of the `{category}`. Settings for the selected `{category}` will appear below.";
            string tooltip      = SkillTooltips.Join("\n\n", path.Index < 0 ? SkillTooltips.Get(path.Field) : null, typeTooltip);

            AddRow(name, new SkillModuleProperty(declaredType), category, SkillInspectorRows.GetKey(edited, name), tooltip);
            return true;
        }

        private void AddRow(string name, EditorProperty editor, string label, string key, string tooltip)
        {
            if (tooltip == null)
            {
                AddPropertyEditor(name, editor, false, label);
                return;
            }

            Button button = new Button { Text = "?", Flat = true, TooltipText = SkillTooltips.ToPlainText(tooltip), FocusMode = Control.FocusModeEnum.None };
            button.Pressed += () => SkillInspectorRows.ToggleTooltip(key);
            AddInlineControl(editor, button, true);

            AddPropertyEditor(name, editor, false, label);

            SkillTooltipBox box = new SkillTooltipBox(editor, key, tooltip) { Visible = false };
            AddCustomControl(box);
            SkillInspectorRows.AddBox(box);
        }

        /// <summary>
        /// Adds a small control before or after the value of a row. Every <see cref="EditorProperty"/> starts with two containers for them, which Godot fills with its own inline controls.
        /// </summary>
        private static void AddInlineControl(EditorProperty editor, Control control, bool isRight)
        {
            Node[] containers = editor.GetChildren(true).Take(2).ToArray();

            if (containers.Length == 2 && containers.All(container => container.GetType() == typeof(HBoxContainer)))
            {
                containers[isRight ? 1 : 0].AddChild(control);
            }
            else
            {
                GD.PushError("Quantum Skills: this Godot version builds inspector rows in another way, tooltip buttons and override toggles are missing.");
                control.QueueFree();
            }
        }

        private static void AddOverrideToggle(EditorProperty editor, GodotObject edited, string togglePath)
        {
            CheckBox checkBox = new CheckBox { TooltipText = "Override", ButtonPressed = edited.Get(togglePath).AsBool() };
            checkBox.Toggled += isOn => editor.EmitChanged(togglePath, isOn);

            AddInlineControl(editor, checkBox, false);
            SkillInspectorRows.AddOverride(editor, checkBox, edited, togglePath);
        }

        /// <summary>
        /// Returns if a field is the toggle of another field with an <see cref="OverridePropertyAttribute"/>, which shows it.
        /// </summary>
        private static bool IsOverrideToggle(Type owner, FieldInfo field)
        {
            return field.FieldType == typeof(bool) && SerializedFields.Of(owner).Any(other => other.GetCustomAttribute<OverridePropertyAttribute>()?.OverrideField == field.Name);
        }

        /// <summary>
        /// Returns the tooltip of a field that is a struct with a single field, such as a layer mask: Godot shows a row for the inner field only.
        /// </summary>
        private static string GetParentTooltip(GodotObject edited, string name, SkillFieldPath path)
        {
            int separator = name.LastIndexOf('/');

            return separator > 0 && path.Owner.GetType().IsValueType && SerializedFields.Of(path.Owner.GetType()).Length == 1 && SkillFieldPath.TryResolve(edited, name.Substring(0, separator), out SkillFieldPath parent)
                ? SkillTooltips.Get(parent.Field)
                : null;
        }

        /// <summary>
        /// Returns the enum hint of the component types, which are stored as numbers.
        /// </summary>
        private static string GetComponentHint()
        {
            return "None:0," + string.Join(",", ComponentTypeId.Type.Where(type => type != null).OrderBy(type => type.Name, StringComparer.Ordinal).Select(type => $"{type.Name}:{ComponentTypeRef.FromType(type).RawValue}"));
        }

        /// <summary>
        /// Returns the enum hint of the skill groups, or null if the game does not name them.
        /// </summary>
        private static string GetGroupHint(bool includeZero)
        {
            if (_groupHint == null)
            {
                Type groups = typeof(SkillConfig).Assembly.GetTypes().FirstOrDefault(type => type.IsEnum && type.IsDefined(typeof(SkillGroupEnumAttribute)));
                _groupHint = groups != null ? string.Join(",", Enum.GetNames(groups).Select(name => $"{name}:{Convert.ToInt32(Enum.Parse(groups, name))}")) : "";
            }

            if (_groupHint.Length == 0)
                return null;

            return includeZero ? _groupHint : string.Join(",", _groupHint.Split(',').Where(group => group.EndsWith(":0") == false));
        }
    }
}
#endif
