namespace Quantum.Addons.Skills
{
    using System;
    using Photon.Deterministic;
    using Quantum;
    using UnityEngine;

    /// <summary>
    /// Values that replace the values of an <see cref="AuraConfig"/> for a single application of the aura.
    /// </summary>
    /// <remarks>
    /// If the application adds a new aura, all overrides apply.
    /// If the application stacks on an existing aura (see <see cref="AuraConfig.StackPolicy"/>), only <see cref="Stacks"/> and <see cref="Duration"/> apply to it.
    /// The duration is used only if the duration policy is set to <see cref="EAuraDurationPolicy.Override"/> or <see cref="EAuraDurationPolicy.Refresh"/>.
    /// </remarks>
    [Serializable]
    public struct AuraOverrides
    {
        /// <summary>
        /// Enables <see cref="Duration"/> override.
        /// </summary>
        [HideInInspector]
        public bool OverrideDuration;

        /// <summary>
        /// Replaces <see cref="AuraConfig.Duration"/>. If the application stacks on an existing aura, the value is used only by the <c>Override</c> and <c>Refresh</c> duration policies.
        /// </summary>
        [OverrideProperty(nameof(OverrideDuration)), InspectorTooltip]
        public FP Duration;

        /// <summary>
        /// Enables <see cref="TickInterval"/> override.
        /// </summary>
        [HideInInspector]
        public bool OverrideTickInterval;

        /// <summary>
        /// Replaces <see cref="AuraConfig.TickInterval"/>. Used only if the application adds a new aura, an existing aura keeps its tick interval.
        /// </summary>
        [OverrideProperty(nameof(OverrideTickInterval)), InspectorTooltip]
        public FP TickInterval;

        /// <summary>
        /// Enables <see cref="InitialTickOffset"/> override.
        /// </summary>
        [HideInInspector]
        public bool OverrideInitialTickOffset;

        /// <summary>
        /// Replaces <see cref="AuraConfig.InitialTickOffset"/>. Used only if the application adds a new aura.
        /// </summary>
        [OverrideProperty(nameof(OverrideInitialTickOffset)), RangeEx(0.0f, 1.0f), InspectorTooltip]
        public FP InitialTickOffset;

        /// <summary>
        /// Enables <see cref="Stacks"/> override.
        /// </summary>
        [HideInInspector]
        public bool OverrideStacks;

        /// <summary>
        /// Number of stacks added by the application. The default is 1. A value higher than <see cref="AuraConfig.MaxStacks"/> is used as it is.
        /// </summary>
        [OverrideProperty(nameof(OverrideStacks)), InspectorTooltip]
        public byte Stacks;
    }
}
