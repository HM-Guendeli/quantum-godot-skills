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
    /// Selects the entities inside a box aligned with the origin.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class EntitiesInBoxTarget : SkillTarget
    {
        /// <summary>
        /// Size of the box. In 2D only the two axes of the simulation plane are used.
        /// </summary>
        [InspectorTooltip]
        public FPVector3 Size;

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
        /// Maximum number of targets, the ones closest to the origin are preferred. With 0 the number is not limited.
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
            info.Add(new SkillModuleInfo("□", "Targeting Entities in Box"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            int targetsFound = 0;

            if (frame.Unsafe.TryGetPointer(origin, out Transform2D* transform2D))
            {
#if QUANTUM_XY
                FPVector2 offset  = new FPVector2(Offset.X, Offset.Y);
                FPVector2 extents = new FPVector2(Size.X / 2, Size.Y / 2);
#else
                FPVector2 offset  = new FPVector2(Offset.X, Offset.Z);
                FPVector2 extents = new FPVector2(Size.X / 2, Size.Z / 2);
#endif
                Shape2D shape = Shape2D.CreateBox(extents, offset);
                HitCollection hits = frame.Physics2D.OverlapShape(transform2D->Position, transform2D->Rotation, shape, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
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

                    targetsFound += 1;

                    if (MaxTargets > 0 && targetsFound >= MaxTargets)
                        return true;
                }
            }

            if (frame.Unsafe.TryGetPointer(origin, out Transform3D* transform3D))
            {
                FPVector3 extents = new FPVector3(Size.X / 2, Size.Y / 2, Size.Z / 2);
                Shape3D shape = Shape3D.CreateBox(extents, Offset);
                HitCollection3D hits = frame.Physics3D.OverlapShape(transform3D->Position, transform3D->Rotation, shape, LayerMask, (QueryOptions & ~QueryOptions.HitStatics) | QueryOptions.ComputeDetailedInfo);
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
