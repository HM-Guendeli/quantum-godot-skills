namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using UnityEngine;
    using Quantum;
    using Quantum.Collections;

    /// <summary>
    /// Checks if there is a target available.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class HasTargetCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Target to check.
        /// </summary>
        [SerializeReference, Required, InspectorTooltip]
        public SkillTarget Target;

        /// <summary>
        /// Stores the targets in the <see cref="CachedTargets"/> component on the skill data entity when the skill is triggered or activated.
        /// The targets may then be reused by <see cref="CachedTargetsTarget"/>.
        /// </summary>
        [InspectorTooltip]
        public bool CacheOnActivation;

        /// <inheritdoc/>
        public override string GetDescription() => $"Has Target - {SkillModuleUtility.GetModuleDescription(Target)}";

        /// <inheritdoc/>
        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                bool result = Target.FindTargets(context.Frame, context.Skill, targets);

                if (CacheOnActivation && context.IsActivationPass)
                {
                    CachedTargets* cache = context.GetOrAddSkillData<CachedTargets>();
                    cache->Result = result;

                    QList<TargetRef> cachedTargets = context.Frame.ResolveList(cache->Targets);
                    cachedTargets.Clear();

                    if (result)
                    {
                        targets.CopyTo(cachedTargets);
                    }
                }

                return result ? SkillResult.Success : SkillResult.NoTargets;
            }
            finally
            {
                TargetListPool.Return(targets);
            }
        }
    }
}
