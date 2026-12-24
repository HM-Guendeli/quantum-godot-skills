namespace Quantum.Addons.Skills
{
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Extension methods that serialize the reference types of the addon, for example in commands.
    /// </summary>
    public static class BitStreamExtensions
    {
        /// <summary>
        /// Reads or writes a skill reference.
        /// </summary>
        /// <param name="stream">Stream to read from or write to.</param>
        /// <param name="skillRef">Reference to serialize.</param>
        public static void Serialize(this BitStream stream, ref SkillRef skillRef)
        {
            stream.Serialize(ref skillRef.Owner);
            stream.Serialize(ref skillRef.Id);
        }

        /// <summary>
        /// Reads or writes an aura reference.
        /// </summary>
        /// <param name="stream">Stream to read from or write to.</param>
        /// <param name="auraRef">Reference to serialize.</param>
        public static void Serialize(this BitStream stream, ref AuraRef auraRef)
        {
            stream.Serialize(ref auraRef.Owner);
            stream.Serialize(ref auraRef.Id);
        }

        /// <summary>
        /// Reads or writes a source reference.
        /// </summary>
        /// <param name="stream">Stream to read from or write to.</param>
        /// <param name="sourceRef">Reference to serialize.</param>
        public static void Serialize(this BitStream stream, ref SourceRef sourceRef)
        {
            int type = (int)sourceRef.Type;
            stream.Serialize(ref type);

            switch ((ESourceType)type)
            {
                case ESourceType.Entity:
                {
                    EntityRef entity = stream.Writing ? sourceRef.Entity : default;
                    stream.Serialize(ref entity);
                    sourceRef = new SourceRef(entity);
                    break;
                }
                case ESourceType.Skill:
                {
                    SkillRef skill = stream.Writing ? sourceRef.Skill : default;
                    stream.Serialize(ref skill);
                    sourceRef = new SourceRef(skill);
                    break;
                }
                case ESourceType.Aura:
                {
                    AuraRef aura = stream.Writing ? sourceRef.Aura : default;
                    stream.Serialize(ref aura);
                    sourceRef = new SourceRef(aura);
                    break;
                }
                case ESourceType.StaticCollider:
                {
                    AssetRef map   = stream.Writing ? sourceRef.StaticColliderMap : default;
                    int      index = stream.Writing ? sourceRef.StaticColliderIndex : default;
                    stream.Serialize(ref map);
                    stream.Serialize(ref index);
                    sourceRef = new SourceRef(map, index);
                    break;
                }
                default:
                {
                    sourceRef = SourceRef.None;
                    break;
                }
            }
        }

        /// <summary>
        /// Reads or writes a target reference.
        /// </summary>
        /// <param name="stream">Stream to read from or write to.</param>
        /// <param name="targetRef">Reference to serialize.</param>
        public static void Serialize(this BitStream stream, ref TargetRef targetRef)
        {
            int type = (int)targetRef.Type;
            stream.Serialize(ref type);

            switch ((ETargetType)type)
            {
                case ETargetType.Entity:
                {
                    EntityRef entity = stream.Writing ? targetRef.Entity : default;
                    stream.Serialize(ref entity);
                    targetRef = new TargetRef(entity);
                    break;
                }
                case ETargetType.Transform2D:
                {
                    FPVector2 position = stream.Writing ? targetRef.Position2D : default;
                    FP        rotation = stream.Writing ? targetRef.Rotation2D : default;
                    stream.Serialize(ref position);
                    stream.Serialize(ref rotation);
                    targetRef = new TargetRef(position, rotation);
                    break;
                }
                case ETargetType.Transform3D:
                {
                    FPVector3    position = stream.Writing ? targetRef.Position3D : default;
                    FPQuaternion rotation = stream.Writing ? targetRef.Rotation3D : default;
                    stream.Serialize(ref position);
                    stream.Serialize(ref rotation);
                    targetRef = new TargetRef(position, rotation);
                    break;
                }
                case ETargetType.StaticCollider:
                {
                    AssetRef map   = stream.Writing ? targetRef.StaticColliderMap : default;
                    int      index = stream.Writing ? targetRef.StaticColliderIndex : default;
                    stream.Serialize(ref map);
                    stream.Serialize(ref index);
                    targetRef = new TargetRef(map, index);
                    break;
                }
                default:
                {
                    targetRef = TargetRef.None;
                    break;
                }
            }
        }
    }
}
