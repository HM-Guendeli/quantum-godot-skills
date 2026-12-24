namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Checks if the entity that owns this skill has an aura.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class HasAuraCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Config of the required aura.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<AuraConfig> Config;

        /// <summary>
        /// Limits the check to auras with the selected instigator. With <see cref="EInstigatorPolicy.None"/> the instigator is ignored.
        /// </summary>
        [InspectorTooltip(default, true, true)]
        public EInstigatorPolicy InstigatorPolicy = EInstigatorPolicy.None;

        /// <inheritdoc/>
        public override string GetDescription() => $"Has Aura ({SkillModuleUtility.GetAssetName(Config.Id, "None")})";

        /// <inheritdoc/>
        protected override SkillResult IsValid(SkillContext context, int conditionId)
        {
            if (Config.IsValid == false)
                return SkillResult.InvalidConfiguration;

            if (context.Frame.Unsafe.TryGetPointer(context.Owner, out Auras* auras) == false)
                return SkillResult.MissingComponent;

            SourceRef auraInstigator = InstigatorPolicy.Resolve(context.Frame, context.Skill, context.Owner);

            return auras->HasAura(context.Frame, Config.Id, auraInstigator) ? SkillResult.Success : SkillResult.MissingRequiredAura;
        }
    }
}
