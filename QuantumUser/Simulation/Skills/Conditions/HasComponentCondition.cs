namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Checks if the entity that owns this skill has a component.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class HasComponentCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Type of the required component.
        /// </summary>
        [Required, InspectorTooltip]
        public ComponentTypeRef Component;

        /// <inheritdoc/>
        public override string GetDescription() => SkillModuleUtility.TryGetComponentName(Component, out string componentName) ? $"Has Component ({componentName})" : $"Has Component";

        /// <inheritdoc/>
        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            if (Component.IsValid == false)
                return SkillResult.InvalidConfiguration;

            int componentIndex = ComponentTypeId.GetComponentIndex(Component);
            if (context.Frame.Has(context.Owner, componentIndex))
                return SkillResult.Success;

            return SkillResult.MissingComponent;
        }
    }
}
