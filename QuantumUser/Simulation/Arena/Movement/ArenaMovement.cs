using Photon.Deterministic;
using Quantum.Core;

namespace Quantum
{
    public unsafe partial struct ArenaMovement
    {
        public static readonly FP MaxPitch = 85;

        public FPQuaternion YawRotation    => FPQuaternion.Euler(FP._0, LookRotation.Y, FP._0);
        public FPQuaternion FacingRotation => FPQuaternion.Euler(FP._0, FacingYaw, FP._0);

        internal void Initialize()
        {
            MaxSpeed = BaseSpeed;
        }

        internal void SetLookRotation(FPVector2 lookRotation)
        {
            FP pitch = FPMath.Clamp(lookRotation.X, -MaxPitch, MaxPitch);

            LookRotation = new FPVector2(pitch, WrapAngle(lookRotation.Y));
        }

        internal void FaceTowards(FP targetYaw, FP deltaTime)
        {
            FP delta = WrapAngle(targetYaw - FacingYaw);
            FP step  = RotationSpeed * deltaTime;

            FacingYaw = WrapAngle(FacingYaw + FPMath.Clamp(delta, -step, step));
        }

        internal void AddImpulse(FrameBase frame, EntityRef entity, FPVector3 impulse)
        {
            if (frame.Unsafe.TryGetPointer(entity, out PhysicsBody3D* body) == false)
                return;

            body->AddLinearImpulse(impulse);
        }

        internal void Steer(FrameBase frame, PhysicsBody3D* body, FPVector3 direction)
        {
            FPVector3 velocity   = body->Velocity;
            FPVector3 horizontal = new FPVector3(velocity.X, FP._0, velocity.Z);

            if (direction == default)
            {
                horizontal = FPVector3.MoveTowards(horizontal, FPVector3.Zero, Deceleration * frame.DeltaTime);
            }
            else
            {
                FP speed = horizontal.SqrMagnitude > MaxSpeed * MaxSpeed ? Deceleration : Acceleration;

                horizontal = FPVector3.MoveTowards(horizontal, direction * MaxSpeed, speed * frame.DeltaTime);
            }

            body->Velocity = new FPVector3(horizontal.X, velocity.Y, horizontal.Z);
        }

        internal void UpdateGravity(PhysicsBody3D* body)
        {
            body->GravityScale = body->Velocity.Y >= 0 ? UpGravityScale : DownGravityScale;
        }

        internal void Jump(PhysicsBody3D* body)
        {
            body->Velocity = new FPVector3(body->Velocity.X, JumpImpulse, body->Velocity.Z);
        }

        internal void ResetSpeed()
        {
            MaxSpeed = BaseSpeed;
        }

        internal static FP GetYaw(FPVector3 direction)
        {
            return FPMath.Atan2(direction.X, direction.Z) * FP.Rad2Deg;
        }

        private static FP WrapAngle(FP angle)
        {
            while (angle >  180) { angle -= 360; }
            while (angle < -180) { angle += 360; }

            return angle;
        }
    }
}
