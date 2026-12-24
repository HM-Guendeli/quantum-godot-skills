namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Tries to activate another skill on the entity that owns this skill.
    /// The skill goes through the regular activation: its cooldowns, charges, group and conditions are checked, and the skill is not activated if any of them fails.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class ActivateSkillAction : FilteredSkillAction
    {
        /// <summary>
        /// Config of the skill to activate.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<SkillConfig> Config;

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            AssetRef assetRef = Config.Id;
            Skills* skills = context.GetSkills();
            skills->ActivateSkill(context.Frame, assetRef);
        }
    }
}
