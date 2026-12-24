namespace Quantum
{
    /// <summary>
    /// Type of the object referenced by a <see cref="TargetRef"/>.
    /// </summary>
    public enum ETargetType
    {
        /// <summary>
        /// Default reference, not set.
        /// </summary>
        None = 0,

        /// <summary>
        /// The reference points to an entity.
        /// </summary>
        Entity = TargetRef.RAWTREN,

        /// <summary>
        /// The reference holds a 2D transform.
        /// </summary>
        Transform2D = TargetRef.RAWTRT2,

        /// <summary>
        /// The reference holds a 3D transform.
        /// </summary>
        Transform3D = TargetRef.RAWTRT3,

        /// <summary>
        /// The reference points to a static collider.
        /// </summary>
        StaticCollider = TargetRef.RAWTRSC,
    }
}
