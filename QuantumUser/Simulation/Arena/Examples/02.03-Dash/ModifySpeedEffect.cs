using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Changes the maximum movement speed of the targets.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class ModifySpeedEffect : SkillEffect
    {
        /// <summary>
        /// Meters per second added to the maximum movement speed, a negative value slows the targets down. The speed never drops below 0.
        /// </summary>
        [InspectorTooltip]
        public FP SpeedChange;

        public override string GetDescription() => $"Speed {SpeedChange.AsDouble:+0.##;-0.##;0}";

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            foreach (TargetRef target in targets)
            {
                if (frame.Unsafe.TryGetPointer(target, out ArenaMovement* movement))
                {
                    movement->MaxSpeed = FPMath.Max(FP._0, movement->MaxSpeed + SpeedChange);
                }
            }
        }
    }
}
