using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Spawns projectiles at the position of the source, launched in directions evenly spread around it.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class SpawnProjectilesEffect : SkillEffect
    {
        /// <summary>
        /// Entity prototype of the projectile. The projectile is linked to the source, so it knows its owner.
        /// </summary>
        [InspectorTooltip]
        public AssetRef<EntityPrototype> Prototype;

        /// <summary>
        /// Number of projectiles spawned.
        /// </summary>
        [InspectorTooltip]
        public int Count = 3;

        /// <summary>
        /// Horizontal speed of the projectiles at launch, in meters per second.
        /// </summary>
        [InspectorTooltip]
        public FP LaunchSpeed;

        /// <summary>
        /// Upward speed of the projectiles at launch, in meters per second.
        /// </summary>
        [InspectorTooltip]
        public FP LaunchUpSpeed;

        public override string GetDescription() => $"Spawn {Count} Projectiles";

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            if (Prototype.Id.IsValid == false || Count <= 0)
                return;

            if (frame.Unsafe.TryGetPointer(source, out Transform3D* origin) == false)
                return;

            FPVector3 forward = origin->Forward.XOZ;
            forward = forward.SqrMagnitude > 0 ? forward.Normalized : FPVector3.Forward;

            FP step = (FP)360 / Count;

            for (int i = 0; i < Count; ++i)
            {
                EntityRef entity = frame.Create(Prototype);

                source.LinkTo(frame, entity);

                FPVector3 direction = FPQuaternion.AngleAxis(step * i, FPVector3.Up) * forward;

                if (frame.Unsafe.TryGetPointer(entity, out Transform3D* transform))
                {
                    transform->Teleport(frame, origin->Position, FPQuaternion.LookRotation(direction));
                }

                if (frame.Unsafe.TryGetPointer(entity, out Ballistic* ballistic))
                {
                    ballistic->Velocity = direction * LaunchSpeed + FPVector3.Up * LaunchUpSpeed;
                }
            }
        }
    }
}
