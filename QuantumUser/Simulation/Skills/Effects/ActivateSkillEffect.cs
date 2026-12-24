namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Tries to activate a skill on every target that has a <see cref="Skills"/> component with that skill.
    /// The skill is activated the same way as if the target activated it itself: its cooldowns, charges, group and conditions are checked on the target, and the skill is not activated if any of them fails.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class ActivateSkillEffect : SkillEffect
    {
        /// <summary>
        /// Config of the skill to activate.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<SkillConfig> Config;

        /// <inheritdoc/>
        public override string GetDescription() => $"Activate Skill ({SkillModuleUtility.GetAssetName(Config.Id, "None")})";

        /// <inheritdoc/>
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            for (int i = 0, count = targets.Count; i < count; ++i)
            {
                if (frame.Unsafe.TryGetPointer(targets[i], out Skills* skills))
                {
                    skills->ActivateSkill(frame, Config.Id);
                }
            }
        }
    }
}
