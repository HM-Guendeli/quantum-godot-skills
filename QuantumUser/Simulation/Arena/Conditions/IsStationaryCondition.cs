using System;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Checks if the owner stands still. Fails with <see cref="SkillResult.NotStationary"/> otherwise.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class IsStationaryCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Highest speed at which the owner still counts as standing still, in meters per second.
        /// </summary>
        [InspectorTooltip]
        public FP MaxSpeed = FP._0_10;

        public override string GetDescription() => "Is Stationary";

        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            if (context.IsPreviewQuery)
                return SkillResult.Success;

            if (context.Frame.Unsafe.TryGetPointer(context.Owner, out PhysicsBody3D* body) == false)
                return SkillResult.MissingComponent;

            return body->Velocity.SqrMagnitude <= MaxSpeed * MaxSpeed ? SkillResult.Success : SkillResult.NotStationary;
        }
    }
}
