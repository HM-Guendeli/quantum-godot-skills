using System;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Checks if the aim position of the skill is within <see cref="Range"/> of the owner, measured horizontally. Fails with <see cref="SkillResult.OutOfRange"/> otherwise.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class AimRangeCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Maximum horizontal distance between the owner and the aim position, in meters.
        /// </summary>
        [InspectorTooltip]
        public FP Range = 10;

        public override string GetDescription() => $"Aim Within {Range}m";

        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            if (context.IsPreviewQuery)
                return SkillResult.Success;

            if (context.TryGetSkillData<SkillAim>(out SkillAim* aim) == false)
                return SkillResult.OutOfRange;
            if (context.Frame.Unsafe.TryGetPointer(context.Owner, out Transform3D* transform) == false)
                return SkillResult.MissingComponent;

            FPVector3 offset = aim->Position - transform->Position;
            offset.Y = 0;

            return offset.SqrMagnitude <= Range * Range ? SkillResult.Success : SkillResult.OutOfRange;
        }
    }
}
