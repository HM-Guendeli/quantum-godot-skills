namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using UnityEngine;
    using Quantum;

    /// <summary>
    /// Applies a skill effect to the target.
    /// </summary>
    [Serializable][Preserve]
    [Submenu(nameof(Effect))]
    public unsafe partial class ApplyEffectAction : FilteredSkillAction
    {
        /// <summary>
        /// Skill effect that will be applied to the <see cref="Target"/>.
        /// </summary>
        [SerializeReference, Required, InspectorTooltip]
        public SkillEffect Effect;

        /// <summary>
        /// Target the <see cref="Effect"/> is applied to.
        /// </summary>
        [SerializeReference, Required, InspectorTooltip]
        public SkillTarget Target;

        /// <inheritdoc/>
        public override string GetDescription() => $"{(Effect != null ? SkillModuleUtility.GetModuleDescription(Effect) : "Apply Effect (None)")}";

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                Target.FindTargets(context.Frame, context.Skill, targets);
                Effect.Process(context.Frame, context.Skill, targets);
            }
            finally
            {
                TargetListPool.Return(targets);
            }
        }
    }
}
