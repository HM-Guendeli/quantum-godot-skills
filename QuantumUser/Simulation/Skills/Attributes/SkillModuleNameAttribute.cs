namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Sets the display name of a skill module type in the inspector.
    /// </summary>
    /// <remarks>
    /// The name can be a path separated by slashes, for example "Movement/Dash". The module type picker then shows the type in a submenu.
    /// The other places that show the name, such as the module header, show the whole path.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class SkillModuleNameAttribute : Attribute
    {
        /// <summary>
        /// Display name of the module type, optionally a path separated by slashes.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Creates the attribute.
        /// </summary>
        /// <param name="name">Display name of the module type, optionally a path separated by slashes.</param>
        public SkillModuleNameAttribute(string name)
        {
            Name = name;
        }
    }
}
