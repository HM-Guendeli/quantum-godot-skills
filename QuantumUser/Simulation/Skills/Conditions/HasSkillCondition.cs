namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Checks if the entity that owns this skill has a skill.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class HasSkillCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Config of the required skill.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<SkillConfig> Config;

        /// <inheritdoc/>
        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            AssetRef assetRef = Config.Id;

            Skills* skills = context.GetSkills();
            if (skills->HasSkill(context.Frame, assetRef))
                return SkillResult.Success;

            return SkillResult.MissingRequiredSkill;
        }
    }
}
