namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Photon.Deterministic;
    using Quantum;
    using Quantum.Physics3D;

    /// <summary>
    /// Selects the point on the ground below the origin, found by a raycast pointing down. In 2D it selects the transform of the origin.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class GroundRaycastTarget : SkillTarget
    {
        /// <summary>
        /// Height above the origin at which the raycast starts.
        /// </summary>
        [InspectorTooltip]
        public FP Height = FP._0_50;

        /// <summary>
        /// Maximum distance below the origin at which the ground is accepted.
        /// </summary>
        [InspectorTooltip]
        public FP Distance = 10;

        /// <summary>
        /// Physics layers included in the query.
        /// </summary>
        [InspectorTooltip]
        public LayerMask LayerMask = -1;

        /// <summary>
        /// Physics query options that select the collider types included in the query.
        /// </summary>
        [InspectorTooltip]
        public QueryOptions QueryOptions = QueryOptions.HitStatics;

        /// <inheritdoc/>
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("⊥", $"Targeting Ground Raycast ({Distance}m)"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            if (frame.Unsafe.TryGetPointer(origin, out Transform2D* transform2D))
            {
                targets.Add(*transform2D);
                return true;
            }

            if (frame.Unsafe.TryGetPointer(origin, out Transform3D* transform3D))
            {
                FPVector3 start = transform3D->Position + FPVector3.Up * Height;
                Hit3D?    hit   = frame.Physics3D.Raycast(start, -FPVector3.Up, Height + Distance, LayerMask, QueryOptions);

                if (hit.HasValue == false)
                    return false;

                targets.Add(new TargetRef(hit.Value.Point, transform3D->Rotation));
                return true;
            }

            return false;
        }
    }
}
