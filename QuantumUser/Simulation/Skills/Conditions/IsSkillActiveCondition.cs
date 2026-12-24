namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Checks if another skill on the entity that owns this skill is active.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class IsSkillActiveCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Config of the required skill.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<SkillConfig> Config;

        /// <summary>
        /// Also accepts the skill while it is activating.
        /// </summary>
        [InspectorTooltip]
        public bool IsActivating;

        /// <inheritdoc/>
        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            AssetRef assetRef = Config.Id;

            Skills* skills = context.GetSkills();
            if (skills->IsSkillActive(context.Frame, assetRef, IsActivating))
                return SkillResult.Success;

            return SkillResult.RequiredSkillNotActive;
        }
    }
}
