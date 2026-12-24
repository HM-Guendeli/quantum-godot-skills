namespace Quantum
{
    using Photon.Deterministic;
    using Quantum.Addons.Skills;

    /// <summary>
    /// Runtime state of a single aura. Auras are stored in the <see cref="Auras"/> component of their owner entity.
    /// </summary>
    public unsafe partial struct Aura
    {
        /// <summary>
        /// True if the aura is valid.
        /// </summary>
        public bool IsValid => Reference != default;

        /// <summary>
        /// True if the aura has no time limit (<see cref="Duration"/> is negative).
        /// </summary>
        public bool IsInfinite => Duration < FP._0;

        /// <summary>
        /// True if the aura is ticking and executes tick effects based on <see cref="TickInterval"/>.
        /// </summary>
        public bool IsTicking => TickInterval >= FP._0;

        /// <summary>
        /// Time left before the aura expires. Returns 0 for infinite auras.
        /// </summary>
        public FP RemainingTime => Duration > FP._0 ? FPMath.Max(FP._0, Duration - Time) : FP._0;

        /// <summary>
        /// Progress of the duration in range 0 to 1. Returns 0 if the aura is infinite.
        /// </summary>
        public FP Progress => Duration > FP._0 ? FPMath.Clamp01(Time / Duration) : FP._0;

        /// <summary>
        /// Progress towards the next tick in range 0 to 1. Returns 0 if ticking is disabled or if the aura ticks every frame.
        /// </summary>
        public FP TickProgress => TickInterval > FP._0 ? FPMath.Clamp01(TickTime / TickInterval) : FP._0;

        /// <summary>
        /// True while the aura runs its <see cref="AuraConfig.OnActivateEffects"/>.
        /// </summary>
        public bool IsActivating { get => HasFlag(1 << 0); internal set => SetFlag(1 << 0, value); }

        /// <summary>
        /// True while the aura is being removed and runs its <see cref="AuraConfig.OnDeactivateEffects"/>.
        /// The aura is still found by its reference, but not by its config or type, and it cannot be removed or stacked again.
        /// </summary>
        public bool IsDeactivating { get => HasFlag(1 << 1); internal set => SetFlag(1 << 1, value); }

        /// <summary>
        /// True if the aura has been removed and waits to be deleted from the list of <see cref="Auras.Active"/> auras.
        /// </summary>
        public bool IsDestroyed { get => HasFlag(1 << 7); internal set => SetFlag(1 << 7, value); }

        /// <summary>
        /// Creates an aura from a config and optional overrides.
        /// </summary>
        /// <param name="reference">Reference assigned to the aura.</param>
        /// <param name="config">Config of the aura.</param>
        /// <param name="instigator">Instigator of the aura.</param>
        /// <param name="overrides">Values that replace the config values.</param>
        /// <returns>The created aura.</returns>
        internal static Aura Create(AuraRef reference, AuraConfig config, SourceRef instigator, in AuraOverrides overrides)
        {
            FP  tickInterval      = overrides.OverrideTickInterval      ? overrides.TickInterval      : config.TickInterval;
            FP  initialTickOffset = overrides.OverrideInitialTickOffset ? overrides.InitialTickOffset : config.InitialTickOffset;

            Aura aura = default;
            aura.Reference    = reference;
            aura.Config       = config;
            aura.Instigator   = instigator;
            aura.Stacks       = overrides.OverrideStacks ? (byte)System.Math.Max(1, (int)overrides.Stacks) : (byte)1;
            aura.Duration     = overrides.OverrideDuration ? overrides.Duration : config.Duration;
            aura.TickInterval = tickInterval;
            aura.TickTime     = tickInterval * (FP._1 - FPMath.Clamp01(initialTickOffset));

            return aura;
        }

        private bool HasFlag(byte flag)
        {
            return (Flags & flag) == flag;
        }

        private void SetFlag(byte flag, bool value)
        {
            if (value)
            {
                Flags |= flag;
            }
            else
            {
                Flags &= (byte)~flag;
            }
        }
    }
}
