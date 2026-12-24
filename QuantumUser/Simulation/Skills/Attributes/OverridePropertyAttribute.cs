namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// Draws the field with a toggle in front of it. The toggle is bound to a bool field that enables the value.
    /// </summary>
    public class OverridePropertyAttribute : PropertyAttribute
    {
        /// <summary>
        /// Name of the bool field next to the decorated field.
        /// </summary>
        public string OverrideField;

        /// <summary>
        /// Creates the attribute.
        /// </summary>
        /// <param name="overrideField">Name of the bool field next to the decorated field.</param>
        public OverridePropertyAttribute(string overrideField)
        {
            OverrideField = overrideField;
        }
    }
}
