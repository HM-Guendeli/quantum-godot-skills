namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Removes a component from the entity that owns this skill.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class RemoveComponentAction : FilteredSkillAction
    {
        /// <summary>
        /// Type of the component to remove.
        /// </summary>
        [Required, InspectorTooltip]
        public ComponentTypeRef Component;

        /// <inheritdoc/>
        public override string GetDescription() => SkillModuleUtility.TryGetComponentName(Component, out string componentName) ? $"Remove Component ({componentName})" : $"Remove Component";

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            if (Component.IsValid == false)
            {
                Log.Error($"[{context.Frame.Number}] {nameof(SkillConfig)} \"{context.Config.Path}\" has a {nameof(RemoveComponentAction)} with an invalid {nameof(Component)}.");
                return;
            }

            Frame frame = context.Frame;
            if (frame.DestroyPending(context.Owner))
                return;

            int componentIndex = ComponentTypeId.GetComponentIndex(Component);
            if (frame.Has(context.Owner, componentIndex))
            {
                frame.Remove(context.Owner, componentIndex);
            }
        }
    }
}
