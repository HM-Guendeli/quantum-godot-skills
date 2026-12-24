namespace Quantum.Addons.Skills
{
    /// <summary>
    /// Reason a view object is despawned.
    /// </summary>
    public enum EDespawnReason
    {
        /// <summary>
        /// Default, not configured.
        /// </summary>
        None = 0,

        /// <summary>
        /// The predicted event the view object was spawned on was canceled.
        /// </summary>
        Mispredicted = 1,

        /// <summary>
        /// A verified frame confirmed that the skill or aura was deactivated or no longer exists.
        /// </summary>
        Deactivated = 2,

        /// <summary>
        /// The object was removed because the entity view of the owner was deactivated or the game was changed.
        /// </summary>
        Removed = 3,
    }
}
