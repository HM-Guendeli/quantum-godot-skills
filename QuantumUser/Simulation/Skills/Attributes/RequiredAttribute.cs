namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Marks a module field that must be assigned.
    /// The inspector shows a warning on the module while the field is empty.
    /// Only fields declared by the module type itself are checked, not those of its base types.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class RequiredAttribute : Attribute
    {
    }
}
