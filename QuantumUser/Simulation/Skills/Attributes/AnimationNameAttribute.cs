namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Quantum Godot: marks a string field that holds the name of an animation of the characters, without its library.
    /// The inspector shows a menu of the animations, and the validation reports a name that a character does not have.
    /// The characters are the scenes in the project setting "quantum_skills/inspector/character_scenes".
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class AnimationNameAttribute : Attribute
    {
    }
}
