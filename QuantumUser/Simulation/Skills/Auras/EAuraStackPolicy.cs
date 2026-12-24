namespace Quantum.Addons.Skills
{
    /// <summary>
    /// Defines whether a repeated application adds a separate aura or stacks on an existing one.
    /// </summary>
    public enum EAuraStackPolicy
    {
        /// <summary>
        /// Every application adds a separate aura.
        /// </summary>
        None = 0,

        /// <summary>
        /// An application with the same instigator stacks on the existing aura. Different instigators add separate auras.
        /// </summary>
        Instigator = 1,

        /// <summary>
        /// Every application stacks on the existing aura, which takes over the instigator of the latest application.
        /// </summary>
        Any = 2,
    }
}
