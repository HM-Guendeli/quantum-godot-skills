using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Makes the targets invincible, or vulnerable again.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class SetInvincibilityEffect : SkillEffect
    {
        /// <summary>
        /// True makes the targets invincible, false makes them vulnerable again.
        /// </summary>
        [InspectorTooltip]
        public bool IsInvincible;

        public override string GetDescription() => (IsInvincible ? "Set Invincibility" : "Clear Invincibility");

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            foreach (TargetRef target in targets)
            {
                if (frame.Unsafe.TryGetPointer(target, out Attributes* attributes))
                {
                    attributes->IsInvincible = IsInvincible;
                }
            }
        }
    }
}
