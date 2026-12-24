namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Selects a position and rotation, either fixed in the world or relative to the origin. The origin must have a transform, and the result is 2D or 3D like that transform.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class TransformTarget : SkillTarget
    {
        /// <summary>
        /// Space in which the position and rotation are defined.
        /// </summary>
        public enum ESpace
        {
            /// <summary>
            /// The values are used as they are.
            /// </summary>
            World = 0,

            /// <summary>
            /// The values are relative to the position and rotation of the origin.
            /// </summary>
            Local = 1,
        }

        /// <summary>
        /// Position of the target in the selected <see cref="Space"/>. In 2D only the two axes of the simulation plane are used.
        /// </summary>
        [InspectorTooltip]
        public FPVector3 Position;

        /// <summary>
        /// Rotation of the target in the selected <see cref="Space"/> as Euler angles in degrees. In 2D only the rotation around the axis perpendicular to the simulation plane is used.
        /// </summary>
        [InspectorTooltip]
        public FPVector3 Rotation;

        /// <summary>
        /// Space in which <see cref="Position"/> and <see cref="Rotation"/> are defined.
        /// </summary>
        [InspectorTooltip(default, true, true)]
        public ESpace Space = ESpace.Local;

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            TargetRef source = origin;
            if (source.ResolveTransform(frame) == false)
                return false;

            if (source.IsTransform3D)
            {
                FPQuaternion rotation = FPQuaternion.Euler(Rotation);
                FPVector3    position = Position;

                if (Space == ESpace.Local)
                {
                    position = source.Position3D + source.Rotation3D * position;
                    rotation = source.Rotation3D * rotation;
                }

                targets.Add(new TargetRef(position, rotation));
                return true;
            }

            if (source.IsTransform2D)
            {
#if QUANTUM_XY
                FPVector2 position = new FPVector2(Position.X, Position.Y);
                FP        rotation = Rotation.Z * FP.Deg2Rad;
#else
                FPVector2 position = new FPVector2(Position.X, Position.Z);
                FP        rotation = -Rotation.Y * FP.Deg2Rad;
#endif
                if (Space == ESpace.Local)
                {
                    FP sin = FPMath.Sin(source.Rotation2D);
                    FP cos = FPMath.Cos(source.Rotation2D);
                    position = source.Position2D + new FPVector2(position.X * cos - position.Y * sin, position.X * sin + position.Y * cos);
                    rotation = source.Rotation2D + rotation;
                }

                targets.Add(new TargetRef(position, rotation));
                return true;
            }

            return false;
        }
    }
}
