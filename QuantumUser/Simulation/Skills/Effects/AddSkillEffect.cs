namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Adds a skill to every target that has a <see cref="Skills"/> component and does not have the skill yet.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class AddSkillEffect : SkillEffect
    {
        /// <summary>
        /// Config of the skill to add.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<SkillConfig> Config;

        /// <inheritdoc/>
        public override string GetDescription() => $"Add Skill ({SkillModuleUtility.GetAssetName(Config.Id, "None")})";

        /// <inheritdoc/>
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            if (Config.Id.IsValid == false)
            {
                Log.Error($"[{frame.Number}] {nameof(AddSkillEffect)} has an invalid {nameof(Config)}.");
                return;
            }

            for (int i = 0, count = targets.Count; i < count; ++i)
            {
                if (frame.Unsafe.TryGetPointer(targets[i], out Skills* skills))
                {
                    if (skills->HasSkill(frame, Config.Id) == false)
                    {
                        skills->AddSkill(frame, Config.Id);
                    }
                }
            }
        }
    }
}
