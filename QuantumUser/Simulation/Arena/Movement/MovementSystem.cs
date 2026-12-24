using Photon.Deterministic;
using Quantum;

namespace SkillsArena
{
    public unsafe class MovementSystem : SystemMainThread, ISignalOnComponentAdded<ArenaMovement>
    {
        private static readonly FP GroundCheckOffset   = FP._0_10;
        private static readonly FP GroundCheckDistance = FP._0_20;

        public override void Update(Frame frame)
        {
            UpdateMoveForward(frame);
            UpdateMoveToTarget(frame);
            UpdateBallistic(frame);
            UpdateBoomerang(frame);
            UpdateMovement(frame);
        }

        void ISignalOnComponentAdded<ArenaMovement>.OnAdded(Frame frame, EntityRef entity, ArenaMovement* movement)
        {
            movement->Initialize();
        }

        private void UpdateMoveForward(Frame frame)
        {
            ComponentFilter<MoveForward, Transform3D> filter = frame.Filter<MoveForward, Transform3D>();

            while (filter.NextUnsafe(out EntityRef entity, out MoveForward* moveForward, out Transform3D* transform))
            {
                transform->Position += transform->Forward * moveForward->Speed * frame.DeltaTime;
            }
        }

        private void UpdateMoveToTarget(Frame frame)
        {
            ComponentFilter<MoveToTarget, Transform3D> filter = frame.Filter<MoveToTarget, Transform3D>();

            while (filter.NextUnsafe(out EntityRef entity, out MoveToTarget* moveToTarget, out Transform3D* transform))
            {
                if (moveToTarget->HasTarget == false)
                    continue;

                FPVector3 toTarget = moveToTarget->TargetPosition - transform->Position;
                FP        distance = toTarget.Magnitude;
                FP        step     = moveToTarget->Speed * frame.DeltaTime;

                if (distance <= step)
                {
                    transform->Position = moveToTarget->TargetPosition;
                    continue;
                }

                FPVector3 direction = toTarget / distance;

                transform->Position += direction * step;
                transform->Rotation  = FPQuaternion.LookRotation(direction);
            }
        }

        private void UpdateBallistic(Frame frame)
        {
            FPVector3 gravity = frame.SimulationConfig.Physics.Gravity;

            ComponentFilter<Ballistic, Transform3D> filter = frame.Filter<Ballistic, Transform3D>();

            while (filter.NextUnsafe(out EntityRef entity, out Ballistic* ballistic, out Transform3D* transform))
            {
                ballistic->Velocity += gravity * frame.DeltaTime;
                transform->Position += ballistic->Velocity * frame.DeltaTime;

                if (ballistic->Velocity.SqrMagnitude > 0)
                {
                    transform->Rotation = FPQuaternion.LookRotation(ballistic->Velocity);
                }
            }
        }

        private void UpdateBoomerang(Frame frame)
        {
            ComponentFilter<Boomerang, Transform3D> filter = frame.Filter<Boomerang, Transform3D>();

            while (filter.NextUnsafe(out EntityRef entity, out Boomerang* boomerang, out Transform3D* transform))
            {
                FP step = boomerang->Speed * frame.DeltaTime;

                boomerang->ElapsedTime += frame.DeltaTime;

                if (boomerang->ElapsedTime < boomerang->ReturnTime)
                {
                    transform->Position += transform->Forward * step;
                    continue;
                }

                SourceRef source = entity;
                if (source.TryGetOwner(frame, out SourceRef owner) == false || frame.Unsafe.TryGetPointer(owner.Entity, out Transform3D* ownerTransform) == false)
                {
                    frame.Destroy(entity);
                    continue;
                }

                FPVector3 toOwner = ownerTransform->Position - transform->Position;
                toOwner.Y = 0;

                FP distance = toOwner.Magnitude;
                if (distance <= FPMath.Max(boomerang->CatchRadius, step))
                {
                    frame.Destroy(entity);
                    continue;
                }

                FPVector3 direction = toOwner / distance;

                transform->Position += direction * step;
                transform->Rotation  = FPQuaternion.LookRotation(direction);
            }
        }

        private void UpdateMovement(Frame frame)
        {
            ComponentFilter<ArenaMovement, PhysicsBody3D, Transform3D> filter = frame.Filter<ArenaMovement, PhysicsBody3D, Transform3D>();

            while (filter.NextUnsafe(out EntityRef entity, out ArenaMovement* movement, out PhysicsBody3D* body, out Transform3D* transform))
            {
                UpdateMovement(frame, entity, movement, body, transform);
            }
        }

        private void UpdateMovement(Frame frame, EntityRef entity, ArenaMovement* movement, PhysicsBody3D* body, Transform3D* transform)
        {
            if (frame.Unsafe.TryGetPointer(entity, out Attributes* attributes) && attributes->IsAlive == false)
                return;

            movement->IsGrounded = IsGrounded(frame, transform);

            FPVector2 move       = default;
            bool      isStrafing = false;
            bool      isPlayer   = frame.Unsafe.TryGetPointer(entity, out PlayerData* playerData);

            if (isPlayer)
            {
                Input* input = frame.GetPlayerInput(playerData->Player);

                movement->SetLookRotation(input->LookRotation);

                move       = input->MoveDirection;
                isStrafing = input->Strafe.IsDown;

                if (input->Jump.WasPressed && movement->IsGrounded)
                {
                    movement->Jump(body);
                }
            }

            FPVector3 direction = move != default ? movement->YawRotation * move.XOY.Normalized : default;

            movement->UpdateGravity(body);
            movement->Steer(frame, body, direction);

            if (isPlayer == false && movement->RotateTowardsMovement == false)
                return;

            if (isStrafing)
            {
                movement->FacingYaw = movement->LookRotation.Y;
            }
            else
            {
                FP targetYaw = direction != default ? ArenaMovement.GetYaw(direction) : movement->FacingYaw;

                movement->FaceTowards(targetYaw, frame.DeltaTime);
            }

            transform->Rotation = movement->FacingRotation;
        }

        private static bool IsGrounded(Frame frame, Transform3D* transform)
        {
            FPVector3 origin = transform->Position + FPVector3.Up * GroundCheckOffset;

            return frame.Physics3D.Raycast(origin, -FPVector3.Up, GroundCheckDistance, -1, QueryOptions.HitStatics | QueryOptions.HitDynamics).HasValue;
        }
    }
}
