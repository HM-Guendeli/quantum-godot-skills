using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Pushes the targets horizontally away from the source. A target at the position of the source is pushed in its forward direction.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class ApplyImpulseEffect : SkillEffect
    {
        /// <summary>
        /// Strength of the impulse.
        /// </summary>
        [InspectorTooltip]
        public FP Magnitude;

        public override string GetDescription() => $"Impulse {Magnitude}";

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            if (source.ResolveTransform(frame, out TargetRef sourceAsTransformTarget) == false || sourceAsTransformTarget.IsTransform3D == false)
                return;

            FPVector3 origin  = sourceAsTransformTarget.Transform3D.Position;
            FPVector3 forward = sourceAsTransformTarget.Transform3D.Forward;

            foreach (TargetRef target in targets)
            {
                if (frame.Unsafe.TryGetPointer(target, out ArenaMovement* movement) == false)
                    continue;

                FPVector3 direction = forward;

                if (frame.Unsafe.TryGetPointer(target, out Transform3D* transform))
                {
                    FPVector3 offset = transform->Position - origin;
                    offset.Y = 0;

                    if (offset != default)
                    {
                        direction = offset.Normalized;
                    }
                }

                movement->AddImpulse(frame, target.Entity, direction * Magnitude);
            }
        }
    }
}
