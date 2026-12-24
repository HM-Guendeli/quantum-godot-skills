using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;
using Quantum.Physics3D;

namespace Quantum
{
    /// <summary>
    /// Selects the position at <see cref="Distance"/> in front of the origin.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class AimPositionTarget : SkillTarget
    {
        /// <summary>
        /// Distance of the position in front of the origin, in meters.
        /// </summary>
        [InspectorTooltip]
        public FP Distance = 5;

        /// <summary>
        /// If enabled, the position stops just before the first wall or entity in the way. A slightly smaller copy of the origin's collider is cast along the forward direction.
        /// </summary>
        [InspectorTooltip]
        public bool CheckCollisions = false;

        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("\u2605", $"Aim Position ({Distance}m)"));
        }

        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            EntityRef entity = origin.Entity;

            if (frame.Unsafe.TryGetPointer(entity, out Transform3D* transform) == false)
                return false;

            FPVector3 forward  = transform->Forward;
            FP        distance = Distance;

            if (CheckCollisions && frame.Unsafe.TryGetPointer(entity, out PhysicsCollider3D* collider))
            {
                FP skin = FP._0_02;
                distance = GetFreeDistance(frame, entity, GetShape(collider->Shape, skin), skin, transform, forward);
            }

            if (distance <= 0)
                return false;

            targets.Add(new TargetRef(transform->Position + forward * distance));

            return true;
        }

        private FP GetFreeDistance(Frame frame, EntityRef self, Shape3D castShape, FP skin, Transform3D* transform, FPVector3 forward)
        {
            QueryOptions    options = QueryOptions.HitStatics | QueryOptions.HitDynamics | QueryOptions.HitKinematics | QueryOptions.ComputeDetailedInfo;
            HitCollection3D hits    = frame.Physics3D.ShapeCastAll(transform->Position, transform->Rotation, castShape, forward * Distance, -1, options);

            hits.SortCastDistance();

            for (int i = 0; i < hits.Count; ++i)
            {
                if (hits[i].Entity != self)
                    return Distance * hits[i].CastDistanceNormalized - skin;
            }

            return Distance;
        }

        private static Shape3D GetShape(Shape3D shape, FP skin)
        {
            FPVector3    offset   = shape.LocalTransform.Position;
            FPQuaternion rotation = shape.LocalTransform.Rotation;

            switch (shape.Type)
            {
                case Shape3DType.Sphere:
                    return Shape3D.CreateSphere(FPMath.Max(skin, shape.Sphere.Radius - skin), offset);
                case Shape3DType.Capsule:
                    return Shape3D.CreateCapsule(FPMath.Max(skin, shape.Capsule.Radius - skin), shape.Capsule.Extent, offset, rotation);
                case Shape3DType.Box:
                    FPVector3 extents = shape.Box.Extents;
                    return Shape3D.CreateBox(new FPVector3(FPMath.Max(skin, extents.X - skin), FPMath.Max(skin, extents.Y - skin), FPMath.Max(skin, extents.Z - skin)), offset, rotation);
                default:
                    return Shape3D.CreateSphere(FPMath.Max(skin, shape.BroadRadius - skin), offset);
            }
        }
    }
}
