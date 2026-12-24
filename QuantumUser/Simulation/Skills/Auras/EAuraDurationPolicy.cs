namespace Quantum.Addons.Skills
{
    /// <summary>
    /// Defines how the duration of an existing aura changes when a new aura of the same type is applied again. Infinite auras are never changed.
    /// </summary>
    public enum EAuraDurationPolicy
    {
        /// <summary>
        /// The aura keeps its duration and elapsed time.
        /// </summary>
        Keep = 0,

        /// <summary>
        /// The aura restarts with the duration of the new application.
        /// </summary>
        Override = 1,

        /// <summary>
        /// The aura restarts with the duration of the new application, or with its remaining time if that is longer.
        /// </summary>
        Refresh = 2,

        /// <summary>
        /// The duration is extended by <see cref="AuraConfig.DurationExtension"/>, until the remaining time reaches <see cref="AuraConfig.MaxDuration"/>.
        /// The elapsed time is kept.
        /// </summary>
        Extend = 3,
    }
}
