namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// Shows the field in the inspector only if a condition has the expected value.
    /// The condition is a bool field, a bool property or a method without parameters that returns bool.
    /// </summary>
    public class VisibleIfAttribute : PropertyAttribute
    {
        /// <summary>
        /// Name of the bool field, property or method declared next to the decorated field.
        /// </summary>
        public string MemberName;

        /// <summary>
        /// Value of the condition that shows the decorated field.
        /// </summary>
        public bool TargetValue;

        /// <summary>
        /// Creates the attribute.
        /// </summary>
        /// <param name="memberName">Name of the bool field, property or method declared next to the decorated field.</param>
        /// <param name="targetValue">Value of the condition that shows the decorated field.</param>
        public VisibleIfAttribute(string memberName, bool targetValue = true)
        {
            MemberName  = memberName;
            TargetValue = targetValue;
        }
    }
}
