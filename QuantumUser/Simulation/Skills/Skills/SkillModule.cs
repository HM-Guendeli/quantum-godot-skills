namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Base class of all skill modules: conditions, actions, effects and targets.
    /// </summary>
    [Serializable]
    public abstract partial class SkillModule
    {
        /// <summary>
        /// Returns the text that describes the module in the inspector and in debug output. Return null to use the display name of the module type.
        /// </summary>
        /// <returns>Text that describes the module, or null.</returns>
        /// <remarks>
        /// Referenced assets are described by their name in the Unity editor and by their guid everywhere else. The text is allocated on every call.
        /// </remarks>
        public virtual string GetDescription() => default;

        /// <summary>
        /// Collects the symbols shown next to the module in the inspector.
        /// </summary>
        /// <param name="info">List the symbols are added to.</param>
        /// <remarks>
        /// The symbols of the modules nested in the module are collected automatically, unless the module overrides this method.
        /// </remarks>
        public virtual void GetEditorInfo(List<SkillModuleInfo> info) {}
    }
}
