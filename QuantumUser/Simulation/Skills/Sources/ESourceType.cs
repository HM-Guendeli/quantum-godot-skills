namespace Quantum
{
    /// <summary>
    /// Type of the object referenced by a <see cref="SourceRef"/>.
    /// </summary>
    public enum ESourceType
    {
        /// <summary>
        /// Default reference, not set.
        /// </summary>
        None = 0,

        /// <summary>
        /// The reference points to an entity.
        /// </summary>
        Entity = SourceRef.RAWSREN,

        /// <summary>
        /// The reference points to a skill.
        /// </summary>
        Skill = SourceRef.RAWSRSK,

        /// <summary>
        /// The reference points to an aura.
        /// </summary>
        Aura = SourceRef.RAWSRAU,

        /// <summary>
        /// The reference points to a static collider.
        /// </summary>
        StaticCollider = SourceRef.RAWSRSC,
    }
}
