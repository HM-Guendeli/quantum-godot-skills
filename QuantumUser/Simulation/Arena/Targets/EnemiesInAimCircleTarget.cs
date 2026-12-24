using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;
using Quantum.Physics3D;

namespace Quantum
{
    /// <summary>
    /// Selects the living enemies within <see cref="Radius"/> of the aim position of the skill, nearest first.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class EnemiesInAimCircleTarget : SkillTarget
    {
        /// <summary>
        /// Radius of the circle around the aim position, in meters.
        /// </summary>
        [InspectorTooltip]
        public FP Radius = 3;

        /// <summary>
        /// Physics layers included in the query.
        /// </summary>
        [InspectorTooltip]
        public LayerMask LayerMask = -1;

        /// <summary>
        /// Physics query options that select the collider types included in the query.
        /// </summary>
        [InspectorTooltip]
        public QueryOptions QueryOptions = QueryOptions.HitKinematics | QueryOptions.HitDynamics | QueryOptions.HitTriggers;

        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("◯", "Targeting Enemies in Aim Circle"));
        }

        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            EntityRef owner = origin.Entity;

            if (origin.IsSkill == false)
                return false;
            if (Skill.TryGetSkillData(frame, origin.Skill, out SkillAim* aim) == false)
                return false;

            Shape3D         shape     = Shape3D.CreateSphere(Radius);
            HitCollection3D hits      = frame.Physics3D.OverlapShape(aim->Position, FPQuaternion.Identity, shape, LayerMask, QueryOptions | QueryOptions.ComputeDetailedInfo);
            bool            hasTarget = false;

            hits.Sort(aim->Position);

            for (int i = 0; i < hits.Count; ++i)
            {
                Hit3D hit = hits[i];
                if (hit.Entity == owner || IsValidTarget(frame, origin, hit) == false)
                    continue;

                if (targets.Contains(hit.Entity) == false)
                {
                    targets.Add(hit.Entity);
                }

                hasTarget = true;
            }

            return hasTarget;
        }

        private static bool IsValidTarget(Frame frame, SourceRef origin, Hit3D hit)
        {
            if (frame.Unsafe.TryGetPointer(hit.Entity, out Attributes* attributes) == false || attributes->IsAlive == false)
                return false;

            return origin.IsOwnedBy(frame, hit.Entity) == false;
        }
    }
}
