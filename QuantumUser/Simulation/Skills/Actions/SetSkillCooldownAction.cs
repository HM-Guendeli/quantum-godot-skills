namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Sets the remaining cooldown of the skill.
    /// A value set by this action in the <c>Trigger</c> phase is overwritten by default skill config value when the skill becomes active.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class SetSkillCooldownAction : FilteredSkillAction
    {
        /// <summary>
        /// Enable to use the cooldown defined by the skill config, otherwise a custom <see cref="Cooldown"/> is used.
        /// </summary>
        [InspectorTooltip]
        public bool Default = true;

        /// <summary>
        /// Remaining cooldown in seconds. Used if <see cref="Default"/> is disabled.
        /// </summary>
        [VisibleIf(nameof(Default), false), InspectorTooltip]
        public FP Cooldown = 1;

        /// <summary>
        /// Keeps the running cooldown if it is longer than the new one.
        /// </summary>
        [InspectorTooltip]
        public bool KeepHigher = true;

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            Skill* skill = context.Skill;
            FP cooldown = Default ? skill->Cooldown : Cooldown;

            skill->SetCooldown(context.Frame, context.Owner, KeepHigher ? FPMath.Max(skill->RemainingCooldown, cooldown) : cooldown);
        }
    }
}
