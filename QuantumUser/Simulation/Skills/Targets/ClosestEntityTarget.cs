namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Photon.Deterministic;
    using Quantum;
    using Quantum.Physics2D;
    using Quantum.Physics3D;

    /// <summary>
    /// Selects the entity closest to the origin within a radius.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class ClosestEntityTarget : SkillTarget
    {
        /// <summary>
        /// Radius of the search around the origin.
        /// </summary>
        [InspectorTooltip]
        public FP Radius;

        /// <summary>
        /// Physics layers included in the query.
        /// </summary>
        [InspectorTooltip]
        public LayerMask LayerMask = -1;

        /// <summary>
        /// Physics query options that select the collider types included in the query. Static colliders are always excluded.
        /// </summary>
        [InspectorTooltip]
        public QueryOptions QueryOptions = QueryOptions.HitKinematics | QueryOptions.HitDynamics | QueryOptions.HitTriggers;

        /// <summary>
        /// Skips the origin entity.
        /// </summary>
        [InspectorTooltip]
        public bool IgnoreSelf = true;

        /// <inheritdoc/>
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("⦿", "Targeting Closest Entity"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            if (frame.Unsafe.TryGetPointer(origin, out Transform2D* transform2D))
            {
                Shape2D shape = Shape2D.CreateCircle(Radius);
                HitCollection hits = frame.Physics2D.OverlapShape(transform2D->Position, FP._0, shape, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
                hits.Sort(transform2D->Position);

                for (int i = 0; i < hits.Count; ++i)
                {
                    Hit hit = hits[i];
                    if (IgnoreSelf && hit.Entity == origin.Entity)
                        continue;
                    if (IsValidTarget(frame, origin, hit) == false)
                        continue;

                    if (targets.Contains(hit.Entity) == false)
                    {
                        targets.Add(hit.Entity);
                    }

                    return true;
                }
            }

            if (frame.Unsafe.TryGetPointer(origin, out Transform3D* transform3D))
            {
                Shape3D shape = Shape3D.CreateSphere(Radius);
                HitCollection3D hits = frame.Physics3D.OverlapShape(transform3D->Position, FPQuaternion.Identity, shape, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
                hits.Sort(transform3D->Position);

                for (int i = 0; i < hits.Count; ++i)
                {
                    Hit3D hit = hits[i];
                    if (IgnoreSelf && hit.Entity == origin.Entity)
                        continue;
                    if (IsValidTarget(frame, origin, hit) == false)
                        continue;

                    if (targets.Contains(hit.Entity) == false)
                    {
                        targets.Add(hit.Entity);
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Decides whether a 2D physics hit is accepted as a target. Override to filter the targets.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="origin">Source the search starts from.</param>
        /// <param name="hit">Physics hit to validate.</param>
        /// <returns>True to accept the hit as a target, false to skip it.</returns>
        protected virtual bool IsValidTarget(Frame frame, SourceRef origin, Hit hit) => true;

        /// <summary>
        /// Decides whether a 3D physics hit is accepted as a target. Override to filter the targets.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="origin">Source the search starts from.</param>
        /// <param name="hit">Physics hit to validate.</param>
        /// <returns>True to accept the hit as a target, false to skip it.</returns>
        protected virtual bool IsValidTarget(Frame frame, SourceRef origin, Hit3D hit) => true;
    }
}
