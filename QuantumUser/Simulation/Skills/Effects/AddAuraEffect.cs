namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Adds an aura to every target that has an <see cref="Auras"/> component.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class AddAuraEffect : SkillEffect
    {
        /// <summary>
        /// Config of the aura to add.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<AuraConfig> Config;

        /// <summary>
        /// Selects the instigator of the added aura.
        /// </summary>
        [InspectorTooltip(default, true, true)]
        public EInstigatorPolicy InstigatorPolicy = EInstigatorPolicy.Instigator;

        /// <summary>
        /// Override values that replace base values of the aura <see cref="Config"/>.
        /// </summary>
        [InspectorTooltip]
        public AuraOverrides AuraOverrides;

        /// <inheritdoc/>
        public override string GetDescription() => $"Add Aura ({SkillModuleUtility.GetAssetName(Config.Id, "None")})";

        /// <inheritdoc/>
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            if (Config.Id.IsValid == false)
            {
                Log.Error($"[{frame.Number}] {nameof(AddAuraEffect)} has an invalid {nameof(Config)}.");
                return;
            }

            for (int i = 0, count = targets.Count; i < count; ++i)
            {
                EntityRef target = targets[i];

                if (frame.Unsafe.TryGetPointer(target, out Auras* auras))
                {
                    SourceRef auraInstigator = InstigatorPolicy.Resolve(frame, source, target);

                    auras->AddAura(frame, Config.Id, auraInstigator, AuraOverrides);
                }
            }
        }
    }
}
