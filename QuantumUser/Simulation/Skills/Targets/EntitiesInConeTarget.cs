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
    /// Selects the entities inside a cone in front of the origin. In 2D the cone points along the Up vector of the transform, which matches the 3D forward axis, and along the Forward vector with QUANTUM_XY.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class EntitiesInConeTarget : SkillTarget
    {
        /// <summary>
        /// Length of the cone.
        /// </summary>
        [InspectorTooltip]
        public FP Distance;

        /// <summary>
        /// Full angle of the cone in degrees.
        /// </summary>
        [InspectorTooltip]
        public FP Angle;

        /// <summary>
        /// Offset of the shape in the local space of the origin. In 2D only the two axes of the simulation plane are used.
        /// </summary>
        [InspectorTooltip]
        public FPVector3 Offset;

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
        /// Maximum number of targets, the ones closest to the start of the cone are preferred. With 0 the number is not limited.
        /// </summary>
        [InspectorTooltip]
        public int MaxTargets;

        /// <summary>
        /// Skips the origin entity. Without an <see cref="Offset"/> the origin entity sits at the start of the cone and is never selected.
        /// </summary>
        [InspectorTooltip]
        public bool IgnoreSelf;

        /// <inheritdoc/>
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("▽", "Targeting Entities in Cone"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            int targetsFound = 0;

            FP halfAngleCos = FPMath.Cos(Angle / 2 * FP.Deg2Rad);

            if (frame.Unsafe.TryGetPointer(origin, out Transform2D* transform2D))
            {
#if QUANTUM_XY
                FPVector2 offset  = new FPVector2(Offset.X, Offset.Y);
                FPVector2 forward = transform2D->Forward;
#else
                FPVector2 offset  = new FPVector2(Offset.X, Offset.Z);
                FPVector2 forward = transform2D->Up;
#endif
                FPVector2 start = transform2D->Position + transform2D->TransformDirection(offset);
                Shape2D shape = Shape2D.CreateCircle(Distance);
                HitCollection hits = frame.Physics2D.OverlapShape(start, FP._0, shape, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
                hits.Sort(start);

                for (int i = 0; i < hits.Count; ++i)
                {
                    Hit hit = hits[i];
                    if (IgnoreSelf && hit.Entity == origin.Entity)
                        continue;
                    if (frame.Unsafe.TryGetPointer(hit.Entity, out Transform2D* hitTransform) == false)
                        continue;

                    FPVector2 toTarget = hitTransform->Position - start;
                    if (toTarget.SqrMagnitude > FP._0 && FPVector2.Dot(forward, toTarget.Normalized) >= halfAngleCos)
                    {
                        if (IsValidTarget(frame, origin, hit) == false)
                            continue;

                        if (targets.Contains(hit.Entity) == false)
                        {
                            targets.Add(hit.Entity);
                        }

                        targetsFound += 1;

                        if (MaxTargets > 0 && targetsFound >= MaxTargets)
                            return true;
                    }
                }
            }

            if (frame.Unsafe.TryGetPointer(origin, out Transform3D* transform3D))
            {
                FPVector3 start = transform3D->Position + transform3D->Rotation * Offset;
                FPVector3 forward = transform3D->Forward;
                Shape3D shape = Shape3D.CreateSphere(Distance);
                HitCollection3D hits = frame.Physics3D.OverlapShape(start, FPQuaternion.Identity, shape, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
                hits.Sort(start);

                for (int i = 0; i < hits.Count; ++i)
                {
                    Hit3D hit = hits[i];
                    if (IgnoreSelf && hit.Entity == origin.Entity)
                        continue;
                    if (frame.Unsafe.TryGetPointer(hit.Entity, out Transform3D* hitTransform) == false)
                        continue;

                    FPVector3 toTarget = hitTransform->Position - start;
                    if (toTarget.SqrMagnitude > FP._0 && FPVector3.Dot(forward, toTarget.Normalized) >= halfAngleCos)
                    {
                        if (IsValidTarget(frame, origin, hit) == false)
                            continue;

                        if (targets.Contains(hit.Entity) == false)
                        {
                            targets.Add(hit.Entity);
                        }

                        targetsFound += 1;

                        if (MaxTargets > 0 && targetsFound >= MaxTargets)
                            return true;
                    }
                }
            }

            return targetsFound > 0;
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
