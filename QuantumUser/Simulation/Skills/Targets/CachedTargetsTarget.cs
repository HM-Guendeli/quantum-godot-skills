namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Selects the targets stored in the <see cref="CachedTargets"/> component of the origin.
    /// For a skill the component is read from the skill data entity.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class CachedTargetsTarget : SkillTarget
    {
        /// <inheritdoc/>
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("♻", "Using Cached Targets"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            if (origin.IsSkill)
            {
                if (frame.Unsafe.TryGetPointer<Skills>(origin.Entity, out Skills* skills) == false)
                    return false;
                if (skills->TryGetSkill(frame, origin.Skill, out Skill* skill) == false)
                    return false;

                origin = skill->DataEntity;
            }

            if (frame.Unsafe.TryGetPointer(origin, out CachedTargets* cache) == false)
                return false;

            if (cache->Result)
            {
                frame.ResolveList(cache->Targets).MergeTo(targets);
            }

            return cache->Result;
        }
    }
}
