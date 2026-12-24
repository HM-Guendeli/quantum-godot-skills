namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Deactivates all activating and active skills of a selected skill group on the entity that owns this skill.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class DeactivateSkillsByGroupAction : FilteredSkillAction
    {
        /// <summary>
        /// Group of the skills to deactivate.
        /// </summary>
        [Required, SkillGroup, InspectorTooltip]
        public int Group;

        /// <inheritdoc/>
        protected override void Process(SkillContext context)
        {
            if (Group <= 0)
            {
                Log.Error($"[{context.Frame.Number}] {nameof(SkillConfig)} \"{context.Config.Path}\" has a {nameof(DeactivateSkillsByGroupAction)} with an invalid {nameof(Group)}.");
                return;
            }

            Skills* skills = context.GetSkills();
            skills->DeactivateSkills(context.Frame, Group);
        }
    }
}
