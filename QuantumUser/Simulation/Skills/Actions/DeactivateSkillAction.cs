namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Deactivates the first skill with the <see cref="Config"/> on the entity that owns this skill.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class DeactivateSkillAction : FilteredSkillAction
    {
        /// <summary>
        /// Config of the skill to deactivate.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<SkillConfig> Config;

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            AssetRef assetRef = Config.Id;
            Skills* skills = context.GetSkills();
            skills->DeactivateSkill(context.Frame, assetRef);
        }
    }
}
