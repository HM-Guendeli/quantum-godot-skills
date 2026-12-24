namespace Quantum.Prototypes
{
    using Quantum.Addons.Skills;
    using Quantum.Collections;

    /// <summary>
    /// Prototype of the <see cref="Skills"/> component.
    /// </summary>
    public unsafe partial class SkillsPrototype
    {
        /// <summary>
        /// Skills the entity starts with.
        /// </summary>
        [InspectorTooltip]
        public AssetRef<SkillConfig>[] Skills;

        partial void MaterializeUser(Frame frame, ref Quantum.Skills result, in PrototypeMaterializationContext context)
        {
            if (Skills == null || Skills.Length <= 0)
                return;

            QList<SkillCreateInfo> pending = frame.AllocateList<SkillCreateInfo>(Skills.Length);

            for (int i = 0, count = Skills.Length; i < count; ++i)
            {
                SkillConfig skillConfig = frame.FindAsset(Skills[i]);
                if (ReferenceEquals(skillConfig, null))
                {
                    Log.Error($"{nameof(skillConfig)} is not set or not found at {nameof(Skills)}[{i}], skipping...");
                    continue;
                }

                SkillCreateInfo skillInfo = default;
                skillInfo.Config = skillConfig;

                pending.Add(skillInfo);
            }

            result.Pending = pending;
        }
    }
}
