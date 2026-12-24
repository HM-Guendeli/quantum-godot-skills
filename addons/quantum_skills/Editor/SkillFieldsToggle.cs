#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System.Reflection;
    using Godot;
    using Photon.Deterministic;

    /// <summary>
    /// The toggle in front of a group of fields marked with a <see cref="ToggleableFieldsAttribute"/>. It has no field of its own: the value of a control field turns the group off.
    /// </summary>
    internal sealed class SkillFieldsToggle
    {
        private static readonly SkillFieldsToggle _ticking = new SkillFieldsToggle(nameof(SkillConfig.TickInterval), "Enable Ticking",
            "Enables ticking - `Tick` actions / effects are executed repeatedly based on `Tick Interval`. The first tick is delayed by `Initial Tick Offset`.");
        private static readonly SkillFieldsToggle _charges = new SkillFieldsToggle(nameof(SkillConfig.MaxCharges), "Enable Charges",
            "Enables charges - every skill activation requires / consumes one charge. Charges are replenished based on `Recharge Time` up to `Max Charges`.");
        private static readonly SkillFieldsToggle _groups = new SkillFieldsToggle(nameof(SkillConfig.Group), "Enable Groups",
            "Enables groups - only one skill of the same `Group` can be activated at a time. `Group Takeover` defines whether a new activation is refused or deactivates the currently active skill.");

        private SkillFieldsToggle(string controlField, string label, string tooltip)
        {
            ControlField = controlField;
            Label        = label;
            Tooltip      = tooltip;
        }

        /// <summary>Name of the field that turns the group on and off.</summary>
        public string ControlField { get; }

        /// <summary>Label of the toggle.</summary>
        public string Label { get; }

        /// <summary>Tooltip of the toggle, with highlight marks.</summary>
        public string Tooltip { get; }

        /// <summary>
        /// Returns the toggle a field belongs to, or null.
        /// </summary>
        public static SkillFieldsToggle Get(FieldInfo field)
        {
            return field.GetCustomAttribute<ToggleableFieldsAttribute>() switch
            {
                TickFieldsAttribute   => _ticking,
                ChargeFieldsAttribute => _charges,
                GroupFieldsAttribute  => _groups,
                _                     => null,
            };
        }

        /// <summary>
        /// Returns if the fields of the group are used.
        /// </summary>
        public bool IsEnabled(object owner)
        {
            object value = SkillFieldPath.FindField(owner.GetType(), ControlField)?.GetValue(owner);
            return value is FP time ? time >= 0 : value is int count && count > 0;
        }

        /// <summary>
        /// Returns the value of the control field that turns the group on or off, as stored in the property.
        /// </summary>
        public Variant GetControlValue(bool isEnabled)
        {
            if (this == _ticking)
                return isEnabled ? 0 : -FP._1.RawValue;

            return isEnabled ? 1 : 0;
        }
    }

    /// <summary>
    /// Inspector row of a <see cref="SkillFieldsToggle"/>.
    /// </summary>
    [Tool]
    public partial class SkillFieldsToggleProperty : EditorProperty
    {
        private readonly CheckBox _checkBox = new CheckBox { Text = "On" };

        private SkillFieldsToggle _toggle;

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillFieldsToggleProperty()
        {
            AddChild(_checkBox);
            AddFocusable(_checkBox);
            _checkBox.Toggled += OnToggled;
        }

        internal SkillFieldsToggleProperty(SkillFieldsToggle toggle) : this()
        {
            _toggle = toggle;
        }

        public override void _UpdateProperty()
        {
            if (_toggle != null && SkillFieldPath.TryResolve(GetEditedObject(), GetEditedProperty(), out SkillFieldPath path))
            {
                _checkBox.SetPressedNoSignal(_toggle.IsEnabled(path.Owner));
            }
        }

        public override void _SetReadOnly(bool readOnly)
        {
            _checkBox.Disabled = readOnly;
        }

        private void OnToggled(bool isEnabled)
        {
            if (_toggle != null)
            {
                EmitChanged(GetEditedProperty(), _toggle.GetControlValue(isEnabled));
            }
        }
    }
}
#endif
