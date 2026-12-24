using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Deals damage to the targets. The damage is multiplied by the stacks of the aura it comes from and by the damage bonus of the instigator.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class DamageEffect : SkillEffect
    {
        /// <summary>
        /// Damage dealt to each target.
        /// </summary>
        [InspectorTooltip]
        public FP Amount;

        /// <summary>
        /// If enabled, the owner of the source takes no damage.
        /// </summary>
        [InspectorTooltip]
        public bool IgnoreOwner;

        public override string GetDescription() => $"Damage {Amount}";

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            FP amount = Amount;

            if (source.TryGetAura(frame, out Aura* aura))
            {
                amount *= aura->Stacks;
            }

            SourceRef instigator = source;
            while (instigator.IsAura)
            {
                SourceRef auraInstigator = instigator.GetInstigator(frame);
                if (auraInstigator == instigator)
                    break;

                instigator = auraInstigator;
            }

            if (instigator.TryGetComponentInOwner(frame, out SourceRef owner, out Attributes* instigatorAttributes))
            {
                amount *= FP._1 + instigatorAttributes->DamageBonus;

                if (targets.Count > 0)
                {
                    instigatorAttributes->EnterCombat();
                }
            }

            foreach (TargetRef target in targets)
            {
                if (IsIgnored(frame, source, target))
                    continue;

                if (frame.Unsafe.TryGetPointer(target, out Attributes* attributes))
                {
                    attributes->Damage(frame, source, amount);
                }
            }
        }

        private bool IsIgnored(Frame frame, SourceRef source, TargetRef target)
        {
            return IgnoreOwner && source.IsOwnedBy(frame, target);
        }
    }
}
