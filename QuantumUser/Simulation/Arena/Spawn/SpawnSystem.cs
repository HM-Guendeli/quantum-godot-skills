using Quantum;

namespace SkillsArena
{
    public unsafe class SpawnSystem : SystemMainThread, ISignalDeath
    {
        public override void Update(Frame frame)
        {
            UpdateDespawn(frame);
            UpdateRespawn(frame);
        }

        void ISignalDeath.Death(Frame frame, EntityRef entity, SourceRef source, EntityRef owner)
        {
            SetCollisionEnabled(frame, entity, false);
        }

        private void UpdateDespawn(Frame frame)
        {
            ComponentFilter<AutoDespawn> filter = frame.Filter<AutoDespawn>();

            while (filter.NextUnsafe(out EntityRef entity, out AutoDespawn* autoDespawn))
            {
                if (autoDespawn->Time <= 0)
                    continue;

                autoDespawn->Time -= frame.DeltaTime;

                if (autoDespawn->Time <= 0)
                {
                    frame.Destroy(entity);
                }
            }
        }

        private void UpdateRespawn(Frame frame)
        {
            ComponentFilter<AutoRespawn> filter = frame.Filter<AutoRespawn>();

            while (filter.NextUnsafe(out EntityRef entity, out AutoRespawn* autoRespawn))
            {
                bool hasAttributes = frame.Unsafe.TryGetPointer(entity, out Attributes* attributes);

                if (hasAttributes && attributes->IsAlive)
                {
                    autoRespawn->ElapsedTime = default;
                    continue;
                }

                autoRespawn->ElapsedTime += frame.DeltaTime;

                if (autoRespawn->ElapsedTime >= autoRespawn->Delay)
                {
                    autoRespawn->ElapsedTime = default;

                    if (hasAttributes)
                    {
                        attributes->Reset();
                    }

                    SetCollisionEnabled(frame, entity, true);

                    if (frame.Has<PlayerData>(entity))
                    {
                        SpawnPoints.Respawn(frame, entity);
                    }
                }
            }
        }

        private static void SetCollisionEnabled(Frame frame, EntityRef entity, bool isEnabled)
        {
            if (frame.Unsafe.TryGetPointer(entity, out PhysicsCollider3D* collider))
            {
                collider->Enabled = isEnabled;
            }

            if (frame.Unsafe.TryGetPointer(entity, out PhysicsBody3D* body))
            {
                body->Velocity        = default;
                body->AngularVelocity = default;
                body->Enabled         = isEnabled;
            }
        }
    }
}
