namespace Quantum.Addons.Skills
{
    /// <summary>
    /// Phase of a skill or aura event passed to the event handlers of <see cref="SkillsView"/> and <see cref="AurasView"/>.
    /// A handler is called with <see cref="Predicted"/> when the event is raised, then with <see cref="Verified"/> or <see cref="Canceled"/> for the same event key once its frame is verified.
    /// A synced event is passed with <see cref="Predicted"/> and <see cref="Verified"/> at once.
    /// </summary>
    /// <remarks>
    /// Events still waiting for verification when the view is deactivated or its game is changed are dropped without a call.
    /// A handler subscribed while an event is waiting for verification is called with <see cref="Verified"/> or <see cref="Canceled"/> for it without the <see cref="Predicted"/> call.
    /// </remarks>
    public enum EEventPhase
    {
        /// <summary>
        /// The event was raised by a predicted frame. It can still be canceled.
        /// </summary>
        Predicted = 0,

        /// <summary>
        /// A verified frame raised the event too. Its data is final.
        /// </summary>
        Verified = 1,

        /// <summary>
        /// The verified frame did not raise the event, it was mispredicted.
        /// </summary>
        Canceled = 2,
    }
}
