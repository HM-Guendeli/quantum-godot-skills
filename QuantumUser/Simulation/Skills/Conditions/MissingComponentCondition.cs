namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Checks if the entity that owns this skill does not have a component.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class MissingComponentCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Type of the component the entity must not have.
        /// </summary>
        [Required, InspectorTooltip]
        public ComponentTypeRef Component;

        /// <inheritdoc/>
        public override string GetDescription() => SkillModuleUtility.TryGetComponentName(Component, out string componentName) ? $"Missing Component ({componentName})" : $"Missing Component";

        /// <inheritdoc/>
        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            if (Component.IsValid == false)
                return SkillResult.InvalidConfiguration;

            int componentIndex = ComponentTypeId.GetComponentIndex(Component);
            if (context.Frame.Has(context.Owner, componentIndex))
                return SkillResult.BlockedByComponent;

            return SkillResult.Success;
        }
    }
}
