namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Quantum Godot: marks a string field that holds the path of a Godot resource, "uid://" or "res://".
    /// The inspector shows a resource picker with a preview, and the validation reports a file that does not exist.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class ResourcePathAttribute : Attribute
    {
        /// <summary>
        /// Godot class of the resource, for example "Texture2D".
        /// </summary>
        public string Type { get; }

        /// <summary>
        /// Creates the attribute.
        /// </summary>
        /// <param name="type">Godot class of the resource, for example "Texture2D".</param>
        public ResourcePathAttribute(string type)
        {
            Type = type;
        }
    }
}
