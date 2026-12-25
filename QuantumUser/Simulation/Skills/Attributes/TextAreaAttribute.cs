#if !QUANTUM_UNITY
namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Quantum Godot: Unity's attribute of the same name. The inspector shows a string field with it as a text box with several lines.
    /// Godot sets the height of the box, so the line counts have no effect.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class TextAreaAttribute : Attribute
    {
        public TextAreaAttribute()
        {
        }

        public TextAreaAttribute(int minLines, int maxLines)
        {
        }
    }
}
#endif
