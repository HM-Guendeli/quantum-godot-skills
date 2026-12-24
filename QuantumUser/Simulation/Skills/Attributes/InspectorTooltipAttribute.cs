namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// Shows a tooltip for the field in the inspector, with a button that expands it into a box under the field.
    /// The tooltip is the XML summary of the field, followed by an optional custom text.
    /// On an array or a list the box is placed right under the header, above the elements.
    /// </summary>
    public sealed class InspectorTooltipAttribute : DrawerPropertyAttribute
    {
        /// <summary>
        /// Custom text shown after the XML summary of the field.
        /// Text between backticks is highlighted, use it for names of inspector fields.
        /// Two or more consecutive lines in the form "Name - description" are drawn as a table.
        /// </summary>
        public string Tooltip { get; }

        /// <summary>
        /// Shows the XML summary of the field.
        /// </summary>
        public bool ShowXML { get; }

        /// <summary>
        /// Shows the values of an enum field with their XML summaries as a table in the tooltip box. Disabled by default.
        /// </summary>
        public bool ShowEnumValues { get; }

        /// <summary>
        /// Creates the attribute.
        /// </summary>
        /// <param name="tooltip">Custom text shown after the XML summary of the field.</param>
        /// <param name="showXML">Shows the XML summary of the field.</param>
        /// <param name="showEnumValues">Shows the values of an enum field with their XML summaries as a table in the tooltip box.</param>
        public InspectorTooltipAttribute(string tooltip = default, bool showXML = true, bool showEnumValues = false) : base(true)
        {
            Tooltip        = tooltip;
            ShowXML        = showXML;
            ShowEnumValues = showEnumValues;

#if QUANTUM_UNITY
            order = -9000;
#endif
        }
    }
}
