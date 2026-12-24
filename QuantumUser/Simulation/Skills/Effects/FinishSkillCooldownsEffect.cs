namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Finishes cooldowns of all skills of every target.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class FinishSkillCooldownsEffect : SkillEffect
    {
        /// <summary>
        /// Enable to finish the global cooldown.
        /// </summary>
        [InspectorTooltip]
        public bool FinishGlobalCooldown;

        /// <inheritdoc/>
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            for (int i = 0, count = targets.Count; i < count; ++i)
            {
                if (frame.Unsafe.TryGetPointer(targets[i], out Skills* skills))
                {
                    skills->FinishAllCooldowns(frame, FinishGlobalCooldown);
                }
            }
        }
    }
}
