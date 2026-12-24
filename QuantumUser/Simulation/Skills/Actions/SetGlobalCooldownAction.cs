namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Sets the <see cref="Skills"/> global cooldown on the entity that owns this skill.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class SetGlobalCooldownAction : FilteredSkillAction
    {
        /// <summary>
        /// Enable to use the default global cooldown duration, otherwise a custom <see cref="Cooldown"/> is used.
        /// The default comes from <see cref="SkillConfig.GetDefaultGlobalCooldown()"/>.
        /// </summary>
        [GlobalCooldownLabel, InspectorTooltip]
        public bool Default = true;

        /// <summary>
        /// Duration of the global cooldown in seconds. Used if <see cref="Default"/> is disabled.
        /// </summary>
        [VisibleIf(nameof(Default), false), InspectorTooltip]
        public FP Cooldown = 1;

        /// <summary>
        /// Keeps the running global cooldown if it is longer than the new one.
        /// </summary>
        [InspectorTooltip]
        public bool KeepHigher = true;

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            FP cooldown = Default ? SkillConfig.GetDefaultGlobalCooldown() : Cooldown;

            Skills* skills = context.GetSkills();
            skills->GlobalCooldown = KeepHigher ? FPMath.Max(skills->GlobalCooldown, cooldown) : cooldown;
        }
    }
}
