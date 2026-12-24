namespace Quantum.Addons.Skills
{
    using Quantum;
    using Quantum.Collections;

    /// <summary>
    /// Utility methods for skills.
    /// </summary>
    public unsafe static partial class SkillsUtility
    {
        /// <summary>
        /// Gets the skill with the given reference.
        /// </summary>
        /// <param name="skills">List of skills to search.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public static bool TryGetSkill(QList<Skill> skills, SkillRef skillRef, out Skill* skill)
        {
            if (skillRef.IsValid == false)
            {
                skill = default;
                return false;
            }

            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* candidate = skills.GetPointer(i);
                if (candidate->Reference == skillRef)
                {
                    if (candidate->IsDestroyed)
                        break;

                    skill = candidate;
                    return true;
                }
            }

            skill = default;
            return false;
        }

        /// <summary>
        /// Gets the first skill that uses the given config.
        /// </summary>
        /// <param name="skills">List of skills to search.</param>
        /// <param name="config">Config of the skill.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public static bool TryGetSkill(QList<Skill> skills, AssetRef config, out Skill* skill)
        {
            if (config.IsValid == false)
            {
                skill = default;
                return false;
            }

            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* candidate = skills.GetPointer(i);
                if (candidate->Config == config)
                {
                    if (candidate->IsDestroyed)
                        continue;

                    skill = candidate;
                    return true;
                }
            }

            skill = default;
            return false;
        }

        /// <summary>
        /// Gets the first skill with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="skills">List of skills to search.</param>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public static bool TryGetSkill<T>(QList<Skill> skills, Frame frame, out Skill* skill)
        {
            return TryGetSkill(skills, frame, out skill, out T skillConfig);
        }

        /// <summary>
        /// Gets the first skill with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="skills">List of skills to search.</param>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns>True if the skill was found.</returns>
        public static bool TryGetSkill<T>(QList<Skill> skills, Frame frame, out Skill* skill, out T skillConfig)
        {
            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* candidate = skills.GetPointer(i);
                if (candidate->IsDestroyed)
                    continue;

                if (frame.FindAsset<SkillConfig>(candidate->Config) is T config)
                {
                    skill       = candidate;
                    skillConfig = config;
                    return true;
                }
            }

            skill       = default;
            skillConfig = default;

            return false;
        }

        /// <summary>
        /// Gets the first skill in the given state with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="skills">List of skills to search.</param>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="state">State the skill must be in.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public static bool TryGetSkill<T>(QList<Skill> skills, Frame frame, ESkillState state, out Skill* skill)
        {
            return TryGetSkill(skills, frame, state, out skill, out T skillConfig);
        }

        /// <summary>
        /// Gets the first skill in the given state with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="skills">List of skills to search.</param>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="state">State the skill must be in.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns>True if the skill was found.</returns>
        public static bool TryGetSkill<T>(QList<Skill> skills, Frame frame, ESkillState state, out Skill* skill, out T skillConfig)
        {
            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* candidate = skills.GetPointer(i);
                if (candidate->IsDestroyed)
                    continue;
                if (candidate->State != state)
                    continue;

                if (frame.FindAsset<SkillConfig>(candidate->Config) is T config)
                {
                    skill       = candidate;
                    skillConfig = config;
                    return true;
                }
            }

            skill       = default;
            skillConfig = default;

            return false;
        }
    }
}
