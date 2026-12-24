namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Shows the type as a submenu in a type picker.
    /// The submenu lists the types assignable to the field named by <see cref="FieldName"/>.
    /// Selecting one creates an instance of the type with that field assigned, or replaces only that field if the type is already selected.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class SubmenuAttribute : Attribute
    {
        /// <summary>
        /// Name of the field whose assignable types are listed in the submenu. The field must be a single serialized reference.
        /// </summary>
        public string FieldName { get; }

        /// <summary>
        /// Creates the attribute.
        /// </summary>
        /// <param name="fieldName">Name of the field whose assignable types are listed in the submenu.</param>
        public SubmenuAttribute(string fieldName)
        {
            FieldName = fieldName;
        }
    }
}
