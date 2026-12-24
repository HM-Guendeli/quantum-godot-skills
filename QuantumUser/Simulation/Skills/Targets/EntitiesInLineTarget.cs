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
    /// Selects the entities hit by a line in front of the origin. In 2D the line points along the Up vector of the transform, which matches the 3D forward axis, and along the Forward vector with QUANTUM_XY.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class EntitiesInLineTarget : SkillTarget
    {
        /// <summary>
        /// Length of the line.
        /// </summary>
        [InspectorTooltip]
        public FP Distance;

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
        /// Maximum number of targets, the ones closest to the start of the line are preferred. With 0 the number is not limited.
        /// </summary>
        [InspectorTooltip]
        public int MaxTargets;

        /// <summary>
        /// Skips the origin entity.
        /// </summary>
        [InspectorTooltip]
        public bool IgnoreSelf;

        /// <inheritdoc/>
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("┃", "Targeting Entities in Line"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            int targetsFound = 0;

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
                FPVector2 end   = start + forward * Distance;
                HitCollection hits = frame.Physics2D.LinecastAll(start, end, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
                hits.Sort(start);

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

                    targetsFound += 1;

                    if (MaxTargets > 0 && targetsFound >= MaxTargets)
                        return true;
                }
            }

            if (frame.Unsafe.TryGetPointer(origin, out Transform3D* transform3D))
            {
                FPVector3 start = transform3D->Position + transform3D->Rotation * Offset;
                FPVector3 end = start + transform3D->Forward * Distance;
                HitCollection3D hits = frame.Physics3D.LinecastAll(start, end, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
                hits.Sort(start);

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

                    targetsFound += 1;

                    if (MaxTargets > 0 && targetsFound >= MaxTargets)
                        return true;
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
