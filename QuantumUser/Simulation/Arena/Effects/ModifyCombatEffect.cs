using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Changes the damage bonus and the damage reduction of the targets.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class ModifyCombatEffect : SkillEffect
    {
        /// <summary>
        /// Added to the damage bonus of the targets, 0.2 makes them deal 20% more damage.
        /// </summary>
        [InspectorTooltip]
        public FP DamageBonus;

        /// <summary>
        /// Added to the damage reduction of the targets, 0.2 makes them take 20% less damage.
        /// </summary>
        [InspectorTooltip]
        public FP DamageReduction;

        public override string GetDescription() => $"Combat {DamageBonus.AsDouble:+0.##;-0.##;0} dmg, {DamageReduction.AsDouble:+0.##;-0.##;0} res";

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            foreach (TargetRef target in targets)
            {
                if (frame.Unsafe.TryGetPointer(target, out Attributes* attributes))
                {
                    attributes->DamageBonus     += DamageBonus;
                    attributes->DamageReduction += DamageReduction;
                }
            }
        }
    }
}
