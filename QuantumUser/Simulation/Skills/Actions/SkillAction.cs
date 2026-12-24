namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Base class of skill actions. Actions run the logic of a skill in its <c>Trigger</c>, <c>Activate</c>, <c>Tick</c> and <c>Deactivate</c> phases.
    /// </summary>
    [Serializable]
    public abstract partial class SkillAction : SkillModule
    {
        /// <summary>
        /// Called when the skill is triggered.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <param name="actionId">Index of the action in <see cref="SkillConfig.Actions"/>.</param>
        internal virtual void Trigger(SkillContext context, int actionId) {}

        /// <summary>
        /// Called when the skill becomes active.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <param name="actionId">Index of the action in <see cref="SkillConfig.Actions"/>.</param>
        internal virtual void Activate(SkillContext context, int actionId) {}

        /// <summary>
        /// Called when the skill stops being active.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <param name="actionId">Index of the action in <see cref="SkillConfig.Actions"/>.</param>
        internal virtual void Deactivate(SkillContext context, int actionId) {}

        /// <summary>
        /// Called every <see cref="Skill.TickInterval"/> while the skill is active. The interval starts with the value of <see cref="SkillConfig.TickInterval"/>.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <param name="actionId">Index of the action in <see cref="SkillConfig.Actions"/>.</param>
        internal virtual void Tick(SkillContext context, int actionId) {}
    }
}
