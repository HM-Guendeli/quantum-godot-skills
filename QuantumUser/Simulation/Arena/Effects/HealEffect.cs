using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Heals the targets. The amount is multiplied by the stacks of the aura it comes from.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class HealEffect : SkillEffect
    {
        /// <summary>
        /// Health restored to each target.
        /// </summary>
        [InspectorTooltip]
        public FP Amount;

        public override string GetDescription() => $"Heal {Amount}";

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            if (Amount <= 0)
                return;

            FP amount = Amount;

            if (source.TryGetAura(frame, out Aura* aura))
            {
                amount *= aura->Stacks;
            }

            foreach (TargetRef target in targets)
            {
                if (frame.Unsafe.TryGetPointer(target, out Attributes* attributes))
                {
                    attributes->Heal(frame, source, amount);
                }
            }
        }
    }
}
