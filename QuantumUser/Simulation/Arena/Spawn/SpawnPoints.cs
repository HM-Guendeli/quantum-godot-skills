using Photon.Deterministic;
using Quantum;

namespace SkillsArena
{
    public static unsafe class SpawnPoints
    {
        internal static void Respawn(Frame frame, EntityRef entity)
        {
            if (frame.Unsafe.TryGetPointer(entity, out Transform3D* transform) == false)
                return;

            if (TryFindSpawnPoint(frame, entity, out FPVector3 position, out FPQuaternion rotation))
            {
                transform->Teleport(frame, position, rotation);
            }

            if (frame.Unsafe.TryGetPointer(entity, out PhysicsBody3D* body))
            {
                body->Velocity        = default;
                body->AngularVelocity = default;
            }
        }

        private static bool TryFindSpawnPoint(Frame frame, EntityRef self, out FPVector3 position, out FPQuaternion rotation)
        {
            position = default;
            rotation = FPQuaternion.Identity;

            bool isFound = false;
            FP   best    = default;

            ComponentFilter<SpawnPoint, Transform3D> points = frame.Filter<SpawnPoint, Transform3D>();

            while (points.NextUnsafe(out EntityRef point, out SpawnPoint* spawnPoint, out Transform3D* pointTransform))
            {
                FP nearest = FP.UseableMax;

                ComponentFilter<PlayerData, Transform3D> players = frame.Filter<PlayerData, Transform3D>();

                while (players.NextUnsafe(out EntityRef other, out PlayerData* playerData, out Transform3D* otherTransform))
                {
                    if (other == self)
                        continue;

                    if (frame.Unsafe.TryGetPointer(other, out Attributes* attributes) && attributes->IsAlive == false)
                        continue;

                    nearest = FPMath.Min(nearest, FPVector3.DistanceSquared(otherTransform->Position, pointTransform->Position));
                }

                if (isFound == false || nearest > best)
                {
                    isFound  = true;
                    best     = nearest;
                    position = pointTransform->Position;
                    rotation = pointTransform->Rotation;
                }
            }

            return isFound;
        }
    }
}
