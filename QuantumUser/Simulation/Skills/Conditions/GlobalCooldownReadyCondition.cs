namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;

    /// <summary>
    /// Checks if the global cooldown of the <c>Skills</c> component on the entity that owns this skill is ready. The condition is checked only when the skill is triggered.
    /// </summary>
    [Serializable][Preserve]
    public partial class GlobalCooldownReadyCondition : SkillCondition
    {
        /// <inheritdoc/>
        internal override unsafe SkillResult IsValid(SkillContext context, int conditionId, ESkillConditionPhase phase)
        {
            if (phase == ESkillConditionPhase.OnTrigger && context.GetSkills()->IsOnGlobalCooldown)
                return SkillResult.OnGlobalCooldown;

            return SkillResult.Success;
        }
    }
}
