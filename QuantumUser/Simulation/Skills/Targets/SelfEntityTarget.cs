namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Selects the origin itself, for example the owner of the skill.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class SelfEntityTarget : SkillTarget
    {
        /// <inheritdoc/>
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("★", "Targeting Self Entity"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            if (targets.Contains(origin) == false)
            {
                targets.Add(origin);
            }

            return true;
        }
    }
}
