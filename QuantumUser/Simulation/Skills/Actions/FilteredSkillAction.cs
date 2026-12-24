namespace Quantum.Addons.Skills
{
    using System;

    /// <summary>
    /// Base class of actions that run only in a single skill phase selected in the inspector.
    /// </summary>
    [Serializable]
    public abstract partial class FilteredSkillAction : SkillAction
    {
        /// <summary>
        /// Phase in which the action runs.
        /// </summary>
        [InspectorTooltip("None - The action never runs.\nTrigger - The action runs when the skill is triggered.\nActivate - The action runs when the skill becomes active, after the skill's `Activation Time`.\nDeactivate - The action runs when the skill stops being active.\nTick - The action runs every `Tick Interval` of the skill while it is active.")]
        public ESkillActionPhase Phase = ESkillActionPhase.Activate;

        /// <inheritdoc/>
        internal override sealed void Trigger(SkillContext context, int actionId)
        {
            if (Phase == ESkillActionPhase.Trigger)
                Process(context);
        }

        /// <inheritdoc/>
        internal override sealed void Activate(SkillContext context, int actionId)
        {
            if (Phase == ESkillActionPhase.Activate)
                Process(context);
        }

        /// <inheritdoc/>
        internal override sealed void Deactivate(SkillContext context, int actionId)
        {
            if (Phase == ESkillActionPhase.Deactivate)
                Process(context);
        }

        /// <inheritdoc/>
        internal override sealed void Tick(SkillContext context, int actionId)
        {
            if (Phase == ESkillActionPhase.Tick)
                Process(context);
        }

        /// <summary>
        /// Runs the action. Called in the phase selected by <see cref="Phase"/>.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        protected abstract void Process(SkillContext context);
    }
}
