namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using UnityEngine;
    using Quantum;
    using Quantum.Collections;

    /// <summary>
    /// Finds targets and stores them in the <see cref="CachedTargets"/> component on the skill data entity. The targets may then be reused by <see cref="CachedTargetsTarget"/>.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class CacheTargetsAction : FilteredSkillAction
    {
        /// <summary>
        /// Targets to cache in the <see cref="CachedTargets"/> component.
        /// </summary>
        [SerializeReference, Required, InspectorTooltip]
        public SkillTarget Target;

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            CachedTargets* cache = context.GetOrAddSkillData<CachedTargets>();

            QList<TargetRef> targets = context.Frame.ResolveList(cache->Targets);
            targets.Clear();

            cache->Result = Target.FindTargets(context.Frame, context.Skill, targets);
        }
    }
}
