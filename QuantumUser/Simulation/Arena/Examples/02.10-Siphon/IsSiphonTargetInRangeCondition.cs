using System;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Checks if the target drained by the <see cref="SiphonAction"/> is alive and within <see cref="Radius"/> of the owner. Fails with <see cref="SkillResult.NoTargets"/> otherwise.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class IsSiphonTargetInRangeCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Maximum distance between the owner and the drained target, in meters.
        /// </summary>
        [InspectorTooltip]
        public FP Radius = 5;

        public override string GetDescription() => $"Is Siphon Target In Range - {Radius}m";

        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            Frame frame = context.Frame;

            if (frame.Unsafe.TryGetPointer(context.Skill->DataEntity, out SiphonData* data) == false)
                return SkillResult.NoTargets;

            if (frame.Unsafe.TryGetPointer(data->Target, out Attributes* attributes) == false || attributes->IsAlive == false)
                return SkillResult.NoTargets;

            if (frame.Unsafe.TryGetPointer(data->Target, out Transform3D* target) == false || frame.Unsafe.TryGetPointer(context.Owner, out Transform3D* owner) == false)
                return SkillResult.NoTargets;

            return FPVector3.DistanceSquared(owner->Position, target->Position) <= Radius * Radius ? SkillResult.Success : SkillResult.NoTargets;
        }
    }
}
