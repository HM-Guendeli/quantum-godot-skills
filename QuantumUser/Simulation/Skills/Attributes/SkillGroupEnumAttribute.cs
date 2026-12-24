namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Marks the enum that names the skill groups of the game.
    /// Fields marked with <see cref="SkillGroupAttribute"/> then show a dropdown with the enum names instead of an int field.
    /// The default value (0) should represent no group, for example None = 0.
    /// </summary>
    [AttributeUsage(AttributeTargets.Enum)]
    public sealed class SkillGroupEnumAttribute : Attribute
    {
    }
}
