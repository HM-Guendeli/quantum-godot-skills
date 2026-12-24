namespace Quantum.Addons.Skills
{
    /// <summary>
    /// Type of frame the spawn is based on.
    /// </summary>
    public enum ESpawnFrame
    {
        /// <summary>
        /// The object is spawned as soon as the event is raised in a predicted frame and despawned if the event is canceled.
        /// </summary>
        Predicted = 0,

        /// <summary>
        /// The object is spawned after the event is confirmed by a verified frame.
        /// </summary>
        Verified = 1,
    }
}
