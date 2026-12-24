namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Quantum;

    /// <summary>
    /// Removes auras with the given <see cref="Config"/> from every target that has an <see cref="Auras"/> component.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class RemoveAuraEffect : SkillEffect
    {
        /// <summary>
        /// Config of the aura to remove.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<AuraConfig> Config;

        /// <summary>
        /// Limits the removal to auras with the selected instigator. With <see cref="EInstigatorPolicy.None"/> the instigator is ignored.
        /// </summary>
        [InspectorTooltip(default, true, true)]
        public EInstigatorPolicy InstigatorPolicy = EInstigatorPolicy.None;

        /// <summary>
        /// Removes all auras that match <see cref="Config"/> and <see cref="InstigatorPolicy"/>. Otherwise only the first matching aura is removed.
        /// </summary>
        [InspectorTooltip]
        public bool RemoveAll = true;

        /// <inheritdoc/>
        public override string GetDescription() => $"Remove {(RemoveAll ? "Auras" : "Aura")} ({SkillModuleUtility.GetAssetName(Config.Id, "None")})";

        /// <inheritdoc/>
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            for (int i = 0, count = targets.Count; i < count; ++i)
            {
                EntityRef target = targets[i];

                if (frame.Unsafe.TryGetPointer(target, out Auras* auras) == false)
                    continue;

                SourceRef auraInstigator = InstigatorPolicy.Resolve(frame, source, target);

                if (RemoveAll)
                {
                    auras->RemoveAuras(frame, Config.Id, auraInstigator);
                }
                else
                {
                    auras->RemoveAura(frame, Config.Id, auraInstigator);
                }
            }
        }
    }
}
