using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Restores or spends energy of the targets.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class ModifyEnergyEffect : SkillEffect
    {
        /// <summary>
        /// Energy restored with a positive value, spent with a negative value.
        /// </summary>
        [InspectorTooltip]
        public int Amount;

        public override string GetDescription() => (Amount >= 0 ? $"Restore {Amount} Energy" : $"Spend {-Amount} Energy");

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            foreach (TargetRef target in targets)
            {
                if (frame.Unsafe.TryGetPointer(target, out Attributes* attributes))
                {
                    if (Amount >= 0)
                    {
                        attributes->AddEnergy(Amount);
                    }
                    else
                    {
                        attributes->SpendEnergy(-Amount);
                    }
                }
            }
        }
    }
}
