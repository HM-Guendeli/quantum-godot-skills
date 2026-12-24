namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Removes the first skill with the <see cref="Config"/> from every target.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class RemoveSkillEffect : SkillEffect
    {
        /// <summary>
        /// Config of the skill to remove.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<SkillConfig> Config;

        /// <inheritdoc/>
        public override string GetDescription() => $"Remove Skill ({SkillModuleUtility.GetAssetName(Config.Id, "None")})";

        /// <inheritdoc/>
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            for (int i = 0, count = targets.Count; i < count; ++i)
            {
                if (frame.Unsafe.TryGetPointer(targets[i], out Skills* skills))
                {
                    skills->RemoveSkill(frame, Config.Id);
                }
            }
        }
    }
}
