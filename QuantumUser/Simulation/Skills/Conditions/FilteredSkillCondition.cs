namespace Quantum.Addons.Skills
{
    using System;
    using Quantum;

    /// <summary>
    /// Base class of conditions whose phases are selected in the inspector.
    /// </summary>
    [Serializable]
    public abstract unsafe partial class FilteredSkillCondition : SkillCondition
    {
        /// <summary>
        /// Check the condition when the skill is triggered. If the check fails, the skill is not activated.
        /// </summary>
        [InspectorTooltip]
        public bool RequiredOnTrigger = true;

        /// <summary>
        /// Check the condition when the activation time elapses, before the skill becomes active. A failure interrupts the skill.
        /// </summary>
        [InspectorTooltip]
        public bool RequiredOnActivate = true;

        /// <summary>
        /// Check the condition every frame while the skill is activating. A failure interrupts the skill.
        /// </summary>
        [InspectorTooltip]
        public bool RequiredWhileActivating = false;

        /// <summary>
        /// Check the condition every frame while the skill is active. A failure interrupts and deactivates the skill.
        /// </summary>
        [InspectorTooltip]
        public bool RequiredWhileActive = false;

        /// <inheritdoc/>
        internal override sealed SkillResult IsValid(SkillContext context, int conditionId, ESkillConditionPhase phase)
        {
            if (RequiredOnTrigger && phase == ESkillConditionPhase.OnTrigger)
                return IsValid(context, conditionId);
            if (RequiredOnActivate && phase == ESkillConditionPhase.OnActivate)
                return IsValid(context, conditionId);
            if (RequiredWhileActivating && phase == ESkillConditionPhase.WhileActivating)
                return IsValid(context, conditionId);
            if (RequiredWhileActive && phase == ESkillConditionPhase.WhileActive)
                return IsValid(context, conditionId);

            return SkillResult.Success;
        }

        /// <summary>
        /// Condition evaluation. Called in the selected phases only.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <param name="conditionId">Index of the condition in <see cref="SkillConfig.Conditions"/>.</param>
        /// <returns><see cref="SkillResult.Success"/>, or the reason why the condition failed.</returns>
        protected abstract SkillResult IsValid(SkillContext context, int conditionId);
    }
}
