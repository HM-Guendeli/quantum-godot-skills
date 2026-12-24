namespace Quantum
{
    using Photon.Deterministic;
    using Quantum.Addons.Skills;
    using Quantum.Collections;

    /// <summary>
    /// Component that holds the auras of an entity. It is the entry point for querying, adding and removing auras.
    /// </summary>
    /// <remarks>
    /// Query methods are public. Methods that modify auras are internal and therefore available to simulation code only.
    /// Auras added while the component is locked, for example from an effect of another aura, are created when the outermost operation finishes.
    /// </remarks>
    public unsafe partial struct Auras
    {
        /// <summary>
        /// Maximum number of passes over the pending auras in one deferred change. Remaining auras are dropped with an error, which stops aura configs that add each other endlessly.
        /// </summary>
        private const int MaxDeferredChangePasses = 16;

        /// <summary>
        /// True while the auras are being updated by the <see cref="AuraSystem"/>.
        /// </summary>
        internal bool IsInUpdate { get => (Flags & (1 << 0)) != 0; private set => Flags = (byte)(value ? (Flags | (1 << 0)) : (Flags & ~(1 << 0))); }

        /// <summary>
        /// True while an aura operation is in progress.
        /// New auras are queued in the list of <see cref="Pending"/> auras and removed auras stay in the list of <see cref="Active"/> auras until the lock is released.
        /// </summary>
        internal bool IsLocked => LockDepth != 0;

        /// <summary>
        /// True if the component is initialized, which happens when it is added to an entity.
        /// </summary>
        private bool IsInitialized => Entity.IsValid;

        /// <summary>
        /// Returns whether the aura with the given reference exists.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraRef">Reference of the aura.</param>
        /// <returns>True if the aura exists.</returns>
        public bool HasAura(Frame frame, AuraRef auraRef)
        {
            return TryGetAura(frame, auraRef, out Aura* aura);
        }

        /// <summary>
        /// Returns whether any aura uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if an aura with the given config was found.</returns>
        public bool HasAura(Frame frame, AssetRef auraConfig, SourceRef instigator = default)
        {
            return TryGetAura(frame, auraConfig, out Aura* aura, instigator);
        }

        /// <summary>
        /// Returns whether any aura has a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the aura config, either a class derived from <see cref="AuraConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if an aura with a config of that type was found.</returns>
        public bool HasAura<T>(Frame frame, SourceRef instigator = default)
        {
            return TryGetAura<T>(frame, out Aura* aura, out T config, instigator);
        }

        /// <summary>
        /// Gets the aura with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraRef">Reference of the aura.</param>
        /// <param name="aura">Pointer to the aura, or null if the aura was not found.</param>
        /// <returns>True if the aura was found.</returns>
        public bool TryGetAura(Frame frame, AuraRef auraRef, out Aura* aura)
        {
            if (IsInitialized == false)
            {
                aura = default;
                return false;
            }

            if (auraRef.IsValid)
            {
                QList<Aura> auras = frame.ResolveList(Active);
                for (int i = 0, count = auras.Count; i < count; ++i)
                {
                    aura = auras.GetPointer(i);
                    if (aura->Reference == auraRef && aura->IsDestroyed == false)
                        return true;
                }
            }

            aura = default;
            return false;
        }

        /// <summary>
        /// Gets the first aura that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="aura">Pointer to the aura, or null if the aura was not found.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if the aura was found.</returns>
        public bool TryGetAura(Frame frame, AssetRef auraConfig, out Aura* aura, SourceRef instigator = default)
        {
            if (IsInitialized == false)
            {
                aura = default;
                return false;
            }

            if (auraConfig.IsValid)
            {
                QList<Aura> auras = frame.ResolveList(Active);
                for (int i = 0, count = auras.Count; i < count; ++i)
                {
                    aura = auras.GetPointer(i);
                    if (aura->Config == auraConfig && aura->IsDestroyed == false && aura->IsDeactivating == false && (instigator.IsSet == false || aura->Instigator == instigator))
                        return true;
                }
            }

            aura = default;
            return false;
        }

        /// <summary>
        /// Gets the first aura with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the aura config, either a class derived from <see cref="AuraConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="aura">Pointer to the aura, or null if the aura was not found.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if the aura was found.</returns>
        public bool TryGetAura<T>(Frame frame, out Aura* aura, SourceRef instigator = default)
        {
            return TryGetAura(frame, out aura, out T config, instigator);
        }

        /// <summary>
        /// Gets the first aura with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the aura config, either a class derived from <see cref="AuraConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="aura">Pointer to the aura, or null if the aura was not found.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if the aura was found.</returns>
        public bool TryGetAura<T>(Frame frame, out Aura* aura, out T auraConfig, SourceRef instigator = default)
        {
            if (IsInitialized == false)
            {
                aura       = default;
                auraConfig = default;

                return false;
            }

            QList<Aura> auras = frame.ResolveList(Active);
            for (int i = 0, count = auras.Count; i < count; ++i)
            {
                aura = auras.GetPointer(i);
                if (aura->IsDestroyed || aura->IsDeactivating || (instigator.IsSet && aura->Instigator != instigator))
                    continue;

                if (frame.FindAsset<AuraConfig>(aura->Config) is T config)
                {
                    auraConfig = config;
                    return true;
                }
            }

            aura       = default;
            auraConfig = default;

            return false;
        }

        /// <summary>
        /// Gets the instigator of an aura.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraRef">Reference of the aura.</param>
        /// <param name="instigator">Instigator of the aura.</param>
        /// <returns>True if the aura was found and has a valid instigator.</returns>
        public bool TryGetInstigator(Frame frame, AuraRef auraRef, out SourceRef instigator)
        {
            if (TryGetAura(frame, auraRef, out Aura* aura) && aura->Instigator.IsValid)
            {
                instigator = aura->Instigator;
                return true;
            }

            instigator = default;
            return false;
        }

        /// <summary>
        /// Adds an aura.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="instigator">Source credited with the aura.</param>
        /// <returns>Reference of the new aura, or of the existing aura the application stacked on.</returns>
        /// <remarks>
        /// A new aura raises <c>AuraAdded</c> and runs <see cref="AuraConfig.OnActivateEffects"/>.
        /// If the application stacks on an existing aura (see <see cref="AuraConfig.StackPolicy"/>), its stacks and duration are updated.
        /// The aura then raises <c>AuraRefreshed</c> and runs <see cref="AuraConfig.OnRefreshEffects"/>.
        /// With <see cref="EAuraStackPolicy.Any"/> the aura also takes the new instigator.
        /// While the component is locked a new aura is queued and created when the outermost operation finishes, until then its reference does not resolve.
        /// An application that stacks on a queued aura is queued too, one that stacks on an existing aura takes effect immediately.
        /// If the component is not initialized, for example while its entity is being destroyed, nothing is added and <see cref="AuraRef.None"/> is returned.
        /// </remarks>
        /// <exception cref="System.ArgumentException">The config asset was not found.</exception>
        internal AuraRef AddAura(Frame frame, AssetRef auraConfig, SourceRef instigator)
        {
            return AddAura(frame, auraConfig, instigator, default);
        }

        /// <summary>
        /// Adds an aura with values that replace the config values.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="instigator">Source credited with the aura.</param>
        /// <param name="overrides">Values that replace the config values.</param>
        /// <returns>Reference of the new aura, or of the existing aura the application stacked on.</returns>
        /// <remarks>
        /// A new aura raises <c>AuraAdded</c> and runs <see cref="AuraConfig.OnActivateEffects"/>.
        /// If the application stacks on an existing aura (see <see cref="AuraConfig.StackPolicy"/>), its stacks and duration are updated.
        /// The aura then raises <c>AuraRefreshed</c> and runs <see cref="AuraConfig.OnRefreshEffects"/>.
        /// With <see cref="EAuraStackPolicy.Any"/> the aura also takes the new instigator.
        /// While the component is locked a new aura is queued and created when the outermost operation finishes, until then its reference does not resolve.
        /// An application that stacks on a queued aura is queued too, one that stacks on an existing aura takes effect immediately.
        /// If the component is not initialized, for example while its entity is being destroyed, nothing is added and <see cref="AuraRef.None"/> is returned.
        /// </remarks>
        /// <exception cref="System.ArgumentException">The config asset was not found.</exception>
        internal AuraRef AddAura(Frame frame, AssetRef auraConfig, SourceRef instigator, in AuraOverrides overrides)
        {
            if (IsInitialized == false)
                return AuraRef.None;

            AuraConfig config = frame.FindAsset<AuraConfig>(auraConfig);
            if (config == null)
                throw new System.ArgumentException($"Aura config {auraConfig} not found!");

            Aura aura = Aura.Create(new AuraRef(Entity, LastAuraId + 1), config, instigator, overrides);

            if (TryGetStackedAura(frame, config, aura, out Aura* stackedAura))
            {
                AuraRef stackedAuraRef = stackedAura->Reference;

                RefreshAura(frame, stackedAura, config, aura);

                return stackedAuraRef;
            }

            if (IsLocked)
            {
                if (frame.TryResolveList(Pending, out QList<Aura> pendingAuras) == false)
                {
                    pendingAuras = frame.AllocateList<Aura>(2);
                    Pending = pendingAuras;
                }

                if (TryGetStackedPendingAura(pendingAuras, config, aura, out AuraRef pendingAuraRef))
                {
                    aura.Reference = default;

                    pendingAuras.Add(aura);

                    return pendingAuraRef;
                }

                LastAuraId += 1;

                pendingAuras.Add(aura);

                return aura.Reference;
            }

            LastAuraId += 1;

            return CreateAura(frame, config, aura);
        }

        /// <summary>
        /// Removes the aura with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraRef">Reference of the aura.</param>
        /// <returns>True if the aura was found and removed.</returns>
        /// <remarks>
        /// A removed aura runs <see cref="AuraConfig.OnDeactivateEffects"/> and raises <c>AuraRemoved</c>.
        /// </remarks>
        internal bool RemoveAura(Frame frame, AuraRef auraRef)
        {
            if (TryGetAura(frame, auraRef, out Aura* aura))
            {
                return RemoveAura(frame, aura);
            }

            return false;
        }

        /// <summary>
        /// Removes the first aura that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if an aura was found and removed.</returns>
        /// <remarks>
        /// A removed aura runs <see cref="AuraConfig.OnDeactivateEffects"/> and raises <c>AuraRemoved</c>.
        /// </remarks>
        internal bool RemoveAura(Frame frame, AssetRef auraConfig, SourceRef instigator = default)
        {
            if (TryGetAura(frame, auraConfig, out Aura* aura, instigator))
            {
                return RemoveAura(frame, aura);
            }

            return false;
        }

        /// <summary>
        /// Removes all auras that use the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="auraConfig">Config of the auras.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if at least one aura was removed.</returns>
        internal bool RemoveAuras(Frame frame, AssetRef auraConfig, SourceRef instigator = default)
        {
            if (IsInitialized == false)
                return false;

            if (auraConfig.IsValid == false)
                return false;

            LockDepth += 1;

            try
            {
                bool result = false;

                QListPtr<Aura> active = Active;

                QList<Aura> auras = frame.ResolveList(active);
                for (int i = 0, count = auras.Count; i < count; ++i)
                {
                    Aura* aura = auras.GetPointer(i);
                    if (aura->Config == auraConfig && aura->IsDestroyed == false && aura->IsDeactivating == false && (instigator.IsSet == false || aura->Instigator == instigator))
                    {
                        result |= RemoveAura(frame, aura);
                    }

                    if (Active != active)
                        break;
                }

                ApplyDeferredChanges(frame);

                return result;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        /// <summary>
        /// Removes all auras with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the aura config, either a class derived from <see cref="AuraConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="instigator">Limits the search to auras with this instigator. If not set, the instigator is ignored.</param>
        /// <returns>True if at least one aura was removed.</returns>
        internal bool RemoveAuras<T>(Frame frame, SourceRef instigator = default)
        {
            if (IsInitialized == false)
                return false;

            LockDepth += 1;

            try
            {
                bool result = false;

                QListPtr<Aura> active = Active;

                QList<Aura> auras = frame.ResolveList(active);
                for (int i = 0, count = auras.Count; i < count; ++i)
                {
                    Aura* aura = auras.GetPointer(i);
                    if (aura->IsDestroyed || aura->IsDeactivating || (instigator.IsSet && aura->Instigator != instigator))
                        continue;

                    AuraConfig config = frame.FindAsset<AuraConfig>(aura->Config);
                    if (config is not T)
                        continue;

                    result |= RemoveAura(frame, aura, config);

                    if (Active != active)
                        break;
                }

                ApplyDeferredChanges(frame);

                return result;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        /// <summary>
        /// Removes all auras.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="instigator">Limits the removal to auras with this instigator. If not set, the instigator is ignored.</param>
        internal void RemoveAllAuras(Frame frame, SourceRef instigator = default)
        {
            if (IsInitialized == false)
                return;

            LockDepth += 1;

            try
            {
                QListPtr<Aura> active = Active;

                QList<Aura> auras = frame.ResolveList(active);
                for (int i = 0, count = auras.Count; i < count; ++i)
                {
                    Aura* aura = auras.GetPointer(i);
                    if (aura->IsDestroyed == false && aura->IsDeactivating == false && (instigator.IsSet == false || aura->Instigator == instigator))
                    {
                        RemoveAura(frame, aura);
                    }

                    if (Active != active)
                        break;
                }

                ApplyDeferredChanges(frame);
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        /// <summary>
        /// Initializes the component and creates the auras defined by the prototype. Called by the <see cref="AuraSystem"/> when the component is added.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity the component was added to.</param>
        /// <exception cref="System.InvalidOperationException">The component is already initialized.</exception>
        internal void Initialize(Frame frame, EntityRef entity)
        {
            if (IsInitialized)
                throw new System.InvalidOperationException($"{nameof(Auras)} component is already initialized!");

            int auraCount = 4;

            if (frame.TryResolveList(Pending, out QList<Aura> pendingAuras))
            {
                auraCount = System.Math.Max(auraCount, pendingAuras.Count);
            }

            Entity = entity;
            Active = frame.AllocateList<Aura>(auraCount);

            ApplyDeferredChanges(frame);
        }

        /// <summary>
        /// Removes all auras and frees the lists. Called by the <see cref="AuraSystem"/> when the component is removed.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void Deinitialize(Frame frame)
        {
            if (IsInitialized)
            {
                LockDepth += 1;

                try
                {
                    RemoveAllAuras(frame);
                }
                finally
                {
                    LockDepth -= 1;
                }
            }

            frame.TryFreeList(Active);
            frame.TryFreeList(Pending);

            Active  = default;
            Pending = default;
            Entity  = default;
        }

        /// <summary>
        /// Advances the duration and ticks of all auras and removes expired auras. Called by the <see cref="AuraSystem"/> every frame.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <remarks>
        /// An aura is not updated in the frame in which it was added.
        /// </remarks>
        /// <exception cref="System.Exception">The update was called recursively.</exception>
        internal void Update(Frame frame)
        {
            if (IsInitialized == false)
                return;
            if (IsInUpdate)
                throw new System.Exception($"Recursive execution of {nameof(Update)} is not allowed!");

            IsInUpdate = true;
            LockDepth += 1;

            try
            {
                FP deltaTime = frame.DeltaTime;

                QListPtr<Aura> active = Active;

                QList<Aura> auras = frame.ResolveList(active);
                for (int i = 0; i < auras.Count; ++i)
                {
                    Aura* aura = auras.GetPointer(i);
                    if (aura->IsDestroyed)
                        continue;

                    UpdateAura(frame, aura, deltaTime);

                    if (Active != active)
                        break;
                }

                ApplyDeferredChanges(frame);
            }
            finally
            {
                LockDepth -= 1;
                IsInUpdate = false;

                if (LockDepth != 0)
                {
                    Log.Error($"[{frame.Number}] {Entity} finished {nameof(Auras)}.{nameof(Update)}() with {nameof(LockDepth)} = {LockDepth} - there's a leak while modifying auras. Resetting to 0.");
                    LockDepth = 0;
                }
            }
        }

        private void UpdateAura(Frame frame, Aura* aura, FP deltaTime)
        {
            if (aura->ActivationFrame == frame.Number)
                return;

            AuraConfig config = frame.FindAsset<AuraConfig>(aura->Config);
            if (config == null)
            {
                RemoveAura(frame, aura, config);
                return;
            }

            aura->Time += deltaTime;

            if (aura->TickInterval == 0)
            {
                config.Tick(frame, Entity, aura);

                if (aura->IsDestroyed)
                    return;
            }
            else if (aura->TickInterval > 0)
            {
                aura->TickTime = FPMath.Min(aura->TickTime, aura->TickInterval) + deltaTime;

                while (aura->TickInterval > 0 && aura->TickTime >= aura->TickInterval)
                {
                    aura->TickTime -= aura->TickInterval;

                    config.Tick(frame, Entity, aura);

                    if (aura->IsDestroyed)
                        return;
                }

                if (aura->Duration >= 0 && aura->Time >= aura->Duration && aura->TickInterval > 0)
                {
                    FP timeToNextTick = aura->TickInterval - aura->TickTime;
                    if (timeToNextTick < deltaTime * FP._0_50)
                    {
                        aura->TickTime = default;

                        config.Tick(frame, Entity, aura);

                        if (aura->IsDestroyed)
                            return;
                    }
                }
            }

            if (aura->Duration >= 0 && aura->Time >= aura->Duration)
            {
                RemoveAura(frame, aura, config);
            }
        }

        private AuraRef CreateAura(Frame frame, in Aura pendingAura)
        {
            AuraConfig config = frame.FindAsset<AuraConfig>(pendingAura.Config);
            if (config == null)
                return AuraRef.None;

            if (TryGetStackedAura(frame, config, pendingAura, out Aura* stackedAura))
            {
                AuraRef stackedAuraRef = stackedAura->Reference;

                RefreshAura(frame, stackedAura, config, pendingAura);

                return stackedAuraRef;
            }

            return CreateAura(frame, config, pendingAura);
        }

        private AuraRef CreateAura(Frame frame, AuraConfig config, in Aura preparedAura)
        {
            Aura aura = preparedAura;

            if (aura.Reference.IsValid == false)
            {
                LastAuraId += 1;
                aura.Reference = new AuraRef(Entity, LastAuraId);
            }

            aura.ActivationFrame = frame.Number;

            AuraRef auraRef = aura.Reference;

            QList<Aura> auras = frame.ResolveList(Active);
            auras.Add(aura);

            LockDepth += 1;

            try
            {
                frame.Events.AuraAdded(auraRef, config, aura.Instigator);
                frame.Signals.AuraAdded(auraRef, aura.Config, aura.Instigator);

                Aura* createdAura = auras.GetPointer(auras.Count - 1);

                createdAura->IsActivating = true;

                config.Activate(frame, Entity, createdAura);

                createdAura->IsActivating = false;

                if (createdAura->Duration == 0 && createdAura->IsDestroyed == false)
                {
                    RemoveAura(frame, createdAura, config);
                }

                ApplyDeferredChanges(frame);
            }
            finally
            {
                LockDepth -= 1;
            }

            return auraRef;
        }

        private bool RemoveAura(Frame frame, Aura* aura)
        {
            return RemoveAura(frame, aura, frame.FindAsset<AuraConfig>(aura->Config));
        }

        private bool RemoveAura(Frame frame, Aura* aura, AuraConfig config)
        {
            if (aura->IsDeactivating || aura->IsDestroyed)
                return false;

            AuraRef  auraRef    = aura->Reference;
            AssetRef auraConfig = aura->Config;

            LockDepth += 1;

            try
            {
                aura->IsDeactivating = true;

                if (config != null)
                {
                    config.Deactivate(frame, Entity, aura);
                }

                aura->IsDeactivating = false;
                aura->IsDestroyed    = true;

                frame.Events.AuraRemoved(auraRef, config);
                frame.Signals.AuraRemoved(auraRef, auraConfig);

                ApplyDeferredChanges(frame);
            }
            finally
            {
                LockDepth -= 1;
            }

            return true;
        }

        private void RefreshAura(Frame frame, Aura* aura, AuraConfig config, in Aura incomingAura)
        {
            if (config.StackPolicy == EAuraStackPolicy.Any)
            {
                aura->Instigator = incomingAura.Instigator;
            }

            int stacks = System.Math.Min(aura->Stacks + incomingAura.Stacks, (int)config.MaxStacks);
            aura->Stacks = (byte)System.Math.Max(stacks, System.Math.Max((int)aura->Stacks, (int)incomingAura.Stacks));

            RefreshDuration(aura, config, incomingAura.Duration);

            AuraRef   auraRef        = aura->Reference;
            AssetRef  auraConfig     = aura->Config;
            SourceRef auraInstigator = aura->Instigator;

            LockDepth += 1;

            try
            {
                frame.Events.AuraRefreshed(auraRef, config, auraInstigator, aura->Stacks, aura->Duration);
                frame.Signals.AuraRefreshed(auraRef, auraConfig, auraInstigator);

                config.Refresh(frame, Entity, aura);

                if (aura->Duration == 0 && aura->IsDestroyed == false)
                {
                    RemoveAura(frame, aura, config);
                }

                ApplyDeferredChanges(frame);
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        private static void RefreshDuration(Aura* aura, AuraConfig config, FP incomingDuration)
        {
            if (aura->IsInfinite)
                return;

            FP remainingTime = aura->RemainingTime;
            FP duration;

            switch (config.DurationPolicy)
            {
                case EAuraDurationPolicy.Keep:
                    return;
                case EAuraDurationPolicy.Override:
                    duration = incomingDuration;
                    break;
                case EAuraDurationPolicy.Refresh:
                    duration = incomingDuration < 0 ? incomingDuration : FPMath.Max(remainingTime, incomingDuration);
                    break;
                case EAuraDurationPolicy.Extend:
                    FP extension = config.DurationExtension;

                    if (config.MaxDuration > 0)
                    {
                        extension = FPMath.Min(extension, FPMath.Max(FP._0, config.MaxDuration - remainingTime));
                    }

                    aura->Duration += extension;
                    return;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(config.DurationPolicy), config.DurationPolicy, null);
            }

            aura->Time     = default;
            aura->Duration = duration;
        }

        private bool TryGetStackedAura(Frame frame, AuraConfig config, in Aura incomingAura, out Aura* aura)
        {
            aura = default;

            if (config.StackPolicy == EAuraStackPolicy.None)
                return false;

            QList<Aura> auras = frame.ResolveList(Active);

            if (config.StackPolicy == EAuraStackPolicy.Instigator)
            {
                for (int i = 0, count = auras.Count; i < count; ++i)
                {
                    Aura* candidate = auras.GetPointer(i);
                    if (candidate->IsDestroyed == false && candidate->IsDeactivating == false && candidate->Config == incomingAura.Config && candidate->Instigator == incomingAura.Instigator)
                    {
                        aura = candidate;
                        return true;
                    }
                }
            }
            else if (config.StackPolicy == EAuraStackPolicy.Any)
            {
                for (int i = 0, count = auras.Count; i < count; ++i)
                {
                    Aura* candidate = auras.GetPointer(i);
                    if (candidate->IsDestroyed == false && candidate->IsDeactivating == false && candidate->Config == incomingAura.Config)
                    {
                        aura = candidate;
                        return true;
                    }
                }
            }
            else
            {
                throw new System.ArgumentOutOfRangeException(nameof(config.StackPolicy), config.StackPolicy, null);
            }

            return false;
        }

        private static bool TryGetStackedPendingAura(QList<Aura> pendingAuras, AuraConfig config, in Aura incomingAura, out AuraRef auraRef)
        {
            auraRef = default;

            if (config.StackPolicy == EAuraStackPolicy.None)
                return false;

            if (config.StackPolicy == EAuraStackPolicy.Instigator)
            {
                for (int i = 0, count = pendingAuras.Count; i < count; ++i)
                {
                    Aura candidate = pendingAuras[i];
                    if (candidate.Reference.IsValid && candidate.Config == incomingAura.Config && candidate.Instigator == incomingAura.Instigator)
                    {
                        auraRef = candidate.Reference;
                        return true;
                    }
                }
            }
            else if (config.StackPolicy == EAuraStackPolicy.Any)
            {
                for (int i = 0, count = pendingAuras.Count; i < count; ++i)
                {
                    Aura candidate = pendingAuras[i];
                    if (candidate.Reference.IsValid && candidate.Config == incomingAura.Config)
                    {
                        auraRef = candidate.Reference;
                        return true;
                    }
                }
            }
            else
            {
                throw new System.ArgumentOutOfRangeException(nameof(config.StackPolicy), config.StackPolicy, null);
            }

            return false;
        }

        private void ApplyDeferredChanges(Frame frame)
        {
            if (LockDepth > 1)
                return;

            QListPtr<Aura> active = Active;

            if (frame.TryResolveList(active, out QList<Aura> auras) == false)
                return;

            RemoveDestroyedAuras(auras);

            int passes = 0;

            while (frame.TryResolveList(Pending, out QList<Aura> pendingAuras))
            {
                Pending = default;

                if (passes >= MaxDeferredChangePasses)
                {
                    Log.Error($"Auras of entity {Entity} are still adding auras after {MaxDeferredChangePasses} passes, {pendingAuras.Count} pending auras dropped. Check for aura configs that add each other.");
                    frame.FreeList<Aura>(pendingAuras);
                    break;
                }

                passes += 1;

                try
                {
                    for (int i = 0; i < pendingAuras.Count; ++i)
                    {
                        CreateAura(frame, pendingAuras[i]);

                        if (Active != active)
                            break;
                    }
                }
                finally
                {
                    frame.FreeList<Aura>(pendingAuras);
                }

                if (Active != active)
                    return;

                auras = frame.ResolveList(Active);

                RemoveDestroyedAuras(auras);
            }
        }

        private static void RemoveDestroyedAuras(QList<Aura> auras)
        {
            for (int i = auras.Count - 1; i >= 0; --i)
            {
                Aura* aura = auras.GetPointer(i);
                if (aura->IsDestroyed)
                {
                    auras.RemoveAt(i);
                }
            }
        }
    }
}
