namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Adds a component to the entity that owns this skill, unless the entity already has it.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class AddComponentAction : FilteredSkillAction
    {
        /// <summary>
        /// Type of the component to add.
        /// </summary>
        [Required, InspectorTooltip]
        public ComponentTypeRef Component;

        /// <inheritdoc/>
        public override string GetDescription() => SkillModuleUtility.TryGetComponentName(Component, out string componentName) ? $"Add Component ({componentName})" : $"Add Component";

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            if (Component.IsValid == false)
            {
                Log.Error($"[{context.Frame.Number}] {nameof(SkillConfig)} \"{context.Config.Path}\" has an {nameof(AddComponentAction)} with an invalid {nameof(Component)}.");
                return;
            }

            Frame frame = context.Frame;
            if (frame.DestroyPending(context.Owner))
                return;

            int componentIndex = ComponentTypeId.GetComponentIndex(Component);
            if (frame.Has(context.Owner, componentIndex) == false)
            {
                frame.Add(context.Owner, componentIndex, null);
            }
        }
    }
}
