namespace Quantum.Addons.Skills
{
    using System;
    using Quantum;

    /// <summary>
    /// Base class of skill conditions. Conditions decide whether a skill can be activated and whether it can keep running.
    /// </summary>
    [Serializable]
    public abstract partial class SkillCondition : SkillModule
    {
        /// <summary>
        /// Checks the condition in the given phase.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <param name="conditionId">Index of the condition in <see cref="SkillConfig.Conditions"/>.</param>
        /// <param name="phase">Phase in which the condition is checked.</param>
        /// <returns><see cref="SkillResult.Success"/>, or the reason why the condition failed.</returns>
        internal abstract SkillResult IsValid(SkillContext context, int conditionId, ESkillConditionPhase phase);
    }
}
