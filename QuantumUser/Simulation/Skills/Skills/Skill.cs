namespace Quantum
{
    using System;
    using Photon.Deterministic;
    using Quantum.Addons.Skills;

    /// <summary>
    /// Runtime state of a single skill. Skills are stored in the <see cref="Skills"/> component of their owner entity.
    /// </summary>
    public unsafe partial struct Skill
    {
        /// <summary>
        /// True while the skill is triggered and waits for <see cref="SkillConfig.ActivationTime"/> to finish.
        /// </summary>
        public bool IsActivating => State == ESkillState.Activating;

        /// <summary>
        /// True while the skill is active.
        /// </summary>
        public bool IsActive => State == ESkillState.Active;

        /// <summary>
        /// True if the skill is active and executes <c>Tick</c> actions based on <see cref="TickInterval"/>.
        /// </summary>
        public bool IsTicking => State == ESkillState.Active && TickInterval >= 0;

        /// <summary>
        /// True while the cooldown of the skill is running.
        /// Not affected by the global cooldown, see <see cref="Skills.IsOnGlobalCooldown"/>.
        /// </summary>
        public bool IsOnCooldown => RemainingCooldown > 0;

        /// <summary>
        /// True if the skill is limited by charges (<see cref="MaxCharges"/> is greater than 0).
        /// </summary>
        public bool UseCharges => MaxCharges > 0;

        /// <summary>
        /// True if the skill has at least one charge or a free charge, or does not use charges at all.
        /// </summary>
        public bool HasCharges => MaxCharges <= 0 || Charges > 0 || HasFreeCharge;

        /// <summary>
        /// True if the skill belongs to a skill group (<see cref="Group"/> is greater than 0).
        /// </summary>
        public bool UseGroups => Group > 0;

        /// <summary>
        /// Progress of the current state in range 0 to 1. Returns 0 if the state is instant or has no time limit.
        /// </summary>
        public FP StateProgress => StateDuration > FP._0 ? FPMath.Clamp01(StateTime / StateDuration) : FP._0;

        /// <summary>
        /// Progress towards the next tick in range 0 to 1. Returns 0 if ticking is disabled or if the skill ticks every frame.
        /// </summary>
        public FP TickProgress => TickInterval > FP._0 ? FPMath.Clamp01(TickTime / TickInterval) : FP._0;

        /// <summary>
        /// Progress of the cooldown in range 0 to 1, where 1 means the cooldown is finished. Returns 0 if the skill has no cooldown.
        /// Not affected by the global cooldown, see <see cref="Skills.IsOnGlobalCooldown"/>.
        /// </summary>
        public FP CooldownProgress => Cooldown > FP._0 ? FPMath.Clamp01(FP._1 - RemainingCooldown / Cooldown) : FP._0;

        /// <summary>
        /// Progress towards the next charge in range 0 to 1. Returns 0 if the skill has no recharge time.
        /// </summary>
        public FP ChargeProgress => RechargeTime > FP._0 ? FPMath.Clamp01(ChargeTime / RechargeTime) : FP._0;

        /// <summary>
        /// True if the skill is activated automatically when it is added.
        /// </summary>
        public bool AutoActivate { get => HasFlag(1 << 0); private set => SetFlag(1 << 0, value); }

        /// <summary>
        /// True if the skill cannot be activated during the global cooldown and starts the global cooldown when it is triggered.
        /// </summary>
        public bool UseGlobalCooldown { get => HasFlag(1 << 1); private set => SetFlag(1 << 1, value); }

        /// <summary>
        /// True if the data entity of the skill is kept until the skill is removed or reset. If false, the data entity is destroyed whenever the skill returns to the idle state.
        /// </summary>
        public bool HasPersistentData { get => HasFlag(1 << 2); private set => SetFlag(1 << 2, value); }

        /// <summary>
        /// True if activating the skill deactivates the activating and active skills of its group. If false, the activation fails while another skill of the group is activating or active.
        /// </summary>
        public bool GroupTakeover { get => HasFlag(1 << 3); private set => SetFlag(1 << 3, value); }

        /// <summary>
        /// True if the next activation spends no charge. The free charge is used up when the skill becomes active.
        /// </summary>
        public bool HasFreeCharge { get => HasFlag(1 << 4); private set => SetFlag(1 << 4, value); }

        /// <summary>
        /// True if the skill has been removed and waits to be deleted from the list of <see cref="Skills.Active"/> skills.
        /// </summary>
        public bool IsDestroyed { get => HasFlag(1 << 7); internal set => SetFlag(1 << 7, value); }

        /// <summary>
        /// Creates a skill in the initial state defined by the config.
        /// </summary>
        /// <param name="reference">Reference assigned to the skill.</param>
        /// <param name="config">Config of the skill.</param>
        internal Skill(SkillRef reference, SkillConfig config)
        {
            this = default;

            Reference = reference;
            Config    = config;

            SetDefaults(config);
        }

        /// <summary>
        /// Checks whether the skill can be activated. The skill is not modified and no events are raised.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="checkGlobalCooldown">Fails with <see cref="SkillResult.OnGlobalCooldown"/> while the global cooldown is running. Ignored by skills without <see cref="UseGlobalCooldown"/>.</param>
        /// <param name="checkSkillCooldown">Fails with <see cref="SkillResult.OnCooldown"/> while the skill cooldown is running.</param>
        /// <param name="checkSkillCharges">Fails with <see cref="SkillResult.NoCharges"/> if the skill is out of charges.</param>
        /// <param name="isPreviewQuery">Marks the check as a preview, for example to show availability in the UI. Conditions read the value from <see cref="SkillContext.IsPreviewQuery"/>.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill can be activated, otherwise the result of the first check that failed.</returns>
        /// <remarks>
        /// Only the conditions checked when the skill is triggered are evaluated, not those checked when the skill becomes active.
        /// Skill groups are not checked here, use <see cref="Skills.CanActivateSkill(Frame, SkillRef, bool)"/> for the complete check.
        /// </remarks>
        public SkillResult CanActivate(Frame frame, EntityRef owner, bool checkGlobalCooldown = true, bool checkSkillCooldown = true, bool checkSkillCharges = true, bool isPreviewQuery = false)
        {
            if (IsDestroyed)
                return SkillResult.Destroyed;
            if (State != ESkillState.None)
                return SkillResult.NotReady;
            if (checkSkillCooldown && RemainingCooldown > 0)
                return SkillResult.OnCooldown;
            if (checkSkillCharges && HasCharges == false)
                return SkillResult.NoCharges;

            if (checkGlobalCooldown && IsOnGlobalCooldown(frame, owner))
                return SkillResult.OnGlobalCooldown;

            SkillConfig  config  = frame.FindAsset<SkillConfig>(Config);
            SkillContext context = SkillContextPool.Get();

            fixed (Skill* skill = &this)
            {
                context.Initialize(frame, owner, config, skill);
            }

            context.SetPreviewQuery(isPreviewQuery);

            SkillResult result = config.CanActivate(context);

            SkillContextPool.Return(context);

            return result;
        }

        /// <summary>
        /// Activates the skill. If you want to use skill groups, call <see cref="Skills.ActivateSkill(Frame, SkillRef)"/> instead.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill was triggered and not interrupted, otherwise the reason it failed or was interrupted.</returns>
        /// <remarks>
        /// Starts the global cooldown if the skill has <see cref="UseGlobalCooldown"/>, raises <c>SkillTriggered</c> and runs the <c>Trigger</c> actions.
        /// With an activation time of 0 the skill becomes active in the same call.
        /// The skill cooldown starts and a charge is consumed when the skill becomes active.
        /// </remarks>
        internal SkillResult Activate(Frame frame, EntityRef owner)
        {
            if (IsDestroyed)
                return RefuseActivation(frame, owner, SkillResult.Destroyed);
            if (State != ESkillState.None)
                return RefuseActivation(frame, owner, SkillResult.NotReady);
            if (RemainingCooldown > 0)
                return RefuseActivation(frame, owner, SkillResult.OnCooldown);
            if (HasCharges == false)
                return RefuseActivation(frame, owner, SkillResult.NoCharges);

            if (IsOnGlobalCooldown(frame, owner))
                return RefuseActivation(frame, owner, SkillResult.OnGlobalCooldown);

            SkillConfig  config  = frame.FindAsset<SkillConfig>(Config);
            SkillContext context = SkillContextPool.Get();

            fixed (Skill* skill = &this)
            {
                context.Initialize(frame, owner, config, skill);
            }

            context.SetActivationPass(true);

            SkillResult result = config.CanActivate(context);
            if (result != SkillResult.Success)
            {
                SkillContextPool.Return(context);
                return RefuseActivation(frame, owner, result, config);
            }

            TriggerGlobalCooldown(frame, owner);

            SetState(frame, ESkillState.Activating, config.ActivationTime, config.TickInterval);

            frame.Events.SkillTriggered(Reference, config);
            frame.Signals.SkillTriggered(Reference);

            config.Trigger(context);

            if (State != ESkillState.Activating || IsDestroyed)
            {
                SkillContextPool.Return(context);
                return IsDestroyed ? SkillResult.Destroyed : SkillResult.Interrupted;
            }

            if (StateDuration > 0)
            {
                SkillContextPool.Return(context);
                return SkillResult.Success;
            }

            result = HasCharges ? config.CanActivate(context) : SkillResult.NoCharges;
            if (result != SkillResult.Success)
            {
                context.SetActivationPass(false);

                ProcessInterruption(context, result);

                SkillContextPool.Return(context);
                return result;
            }

            RemainingCooldown = Cooldown;

            if (HasFreeCharge)
            {
                HasFreeCharge = false;
            }
            else if (UseCharges)
            {
                Charges -= 1;
            }

            SetState(frame, ESkillState.Active, config.Duration, config.TickInterval, ComputeInitialTickTime(config));

            frame.Events.SkillActivated(Reference, config);
            frame.Signals.SkillActivated(Reference);

            config.Activate(context);

            context.SetActivationPass(false);

            if (StateDuration == 0 && State == ESkillState.Active)
            {
                ProcessDeactivation(context, SkillResult.Success);

                if (UseCharges && RechargeTime == 0 && Charges < MaxCharges && IsDestroyed == false)
                {
                    Charges += 1;
                    ChargeTime = default;

                    frame.Events.SkillReplenished(Reference, config, Charges);
                    frame.Signals.SkillReplenished(Reference, Charges);
                }
            }

            SkillContextPool.Return(context);
            return SkillResult.Success;
        }

        /// <summary>
        /// Deactivates the skill.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="result">Reason of the deactivation. An activating skill is always reported as interrupted, an active skill only if the value is not <see cref="SkillResult.Success"/>.</param>
        /// <returns>True if the skill was activating or active and has been deactivated.</returns>
        internal bool Deactivate(Frame frame, EntityRef owner, SkillResult result = default)
        {
            if (IsDestroyed)
                return false;
            if (State != ESkillState.Activating && State != ESkillState.Active)
                return false;

            SkillConfig  config  = frame.FindAsset<SkillConfig>(Config);
            SkillContext context = SkillContextPool.Get();

            fixed (Skill* skill = &this)
            {
                context.Initialize(frame, owner, config, skill);
            }

            if (State == ESkillState.Activating)
            {
                if (result == SkillResult.Success)
                {
                    result = SkillResult.Interrupted;
                }

                ProcessInterruption(context, result);
            }
            else
            {
                ProcessDeactivation(context, result);
            }

            SkillContextPool.Return(context);
            return true;
        }

        /// <summary>
        /// Finishes the cooldown and raises <c>SkillRefreshed</c> if the skill was on cooldown.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <returns>True unless the skill is destroyed.</returns>
        internal bool FinishCooldown(Frame frame, EntityRef owner)
        {
            if (IsDestroyed)
                return false;

            bool hasFinished = RemainingCooldown > 0;

            RemainingCooldown = 0;

            if (hasFinished)
            {
                SkillConfig config = frame.FindAsset<SkillConfig>(Config);

                frame.Events.SkillRefreshed(Reference, config);
                frame.Signals.SkillRefreshed(Reference);
            }

            return true;
        }

        /// <summary>
        /// Sets the remaining cooldown.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="cooldown">Remaining cooldown in seconds. A value of 0 or less finishes the cooldown.</param>
        /// <returns>True unless the skill is destroyed.</returns>
        internal bool SetCooldown(Frame frame, EntityRef owner, FP cooldown)
        {
            if (IsDestroyed)
                return false;

            if (cooldown <= 0)
                return FinishCooldown(frame, owner);

            RemainingCooldown = cooldown;
            return true;
        }

        /// <summary>
        /// Sets the charges and raises <c>SkillReplenished</c> if their number increased.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="charges">New number of charges. Negative values are clamped to 0, values above <see cref="MaxCharges"/> are kept.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True unless the skill is destroyed or does not use charges.</returns>
        internal bool SetCharges(Frame frame, EntityRef owner, int charges, bool resetChargeTime)
        {
            if (IsDestroyed)
                return false;
            if (UseCharges == false)
                return false;

            bool hasReplenished = charges > Charges;

            Charges = Math.Max(0, charges);

            if (resetChargeTime || Charges >= MaxCharges)
            {
                ChargeTime = default;
            }

            if (hasReplenished)
            {
                SkillConfig config = frame.FindAsset<SkillConfig>(Config);

                frame.Events.SkillReplenished(Reference, config, Charges);
                frame.Signals.SkillReplenished(Reference, Charges);
            }

            return true;
        }

        /// <summary>
        /// Adds charges and raises <c>SkillReplenished</c> if <paramref name="charges"/> is positive.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="charges">Number of charges to add. A negative value removes charges. The result is clamped to 0 but not to <see cref="MaxCharges"/>.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True unless the skill is destroyed or does not use charges.</returns>
        internal bool AddCharges(Frame frame, EntityRef owner, int charges, bool resetChargeTime)
        {
            if (IsDestroyed)
                return false;
            if (UseCharges == false)
                return false;

            Charges = Math.Max(0, Charges + charges);

            if (resetChargeTime || Charges >= MaxCharges)
            {
                ChargeTime = default;
            }

            if (charges > 0)
            {
                SkillConfig config = frame.FindAsset<SkillConfig>(Config);

                frame.Events.SkillReplenished(Reference, config, Charges);
                frame.Signals.SkillReplenished(Reference, Charges);
            }

            return true;
        }

        /// <summary>
        /// Resets the charges to <see cref="SkillConfig.InitialCharges"/>, restarts the progress towards the next charge and raises <c>SkillReplenished</c> if the number of charges increased.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="setMaxCharges">Sets the charges to <see cref="MaxCharges"/> instead.</param>
        /// <returns>True unless the skill is destroyed or does not use charges.</returns>
        internal bool ResetCharges(Frame frame, EntityRef owner, bool setMaxCharges = false)
        {
            if (IsDestroyed)
                return false;
            if (UseCharges == false)
                return false;

            SkillConfig config = null;
            int         charges;

            if (setMaxCharges)
            {
                charges = MaxCharges;
            }
            else
            {
                config  = frame.FindAsset<SkillConfig>(Config);
                charges = Math.Max(0, config.InitialCharges);
            }

            bool hasReplenished = Charges < charges;

            Charges    = charges;
            ChargeTime = default;

            if (hasReplenished)
            {
                if (ReferenceEquals(config, null))
                {
                    config = frame.FindAsset<SkillConfig>(Config);
                }

                frame.Events.SkillReplenished(Reference, config, Charges);
                frame.Signals.SkillReplenished(Reference, Charges);
            }

            return true;
        }

        /// <summary>
        /// Grants or revokes a free charge. With a free charge the next activation spends no charge and is possible even without charges.
        /// </summary>
        /// <param name="hasFreeCharge">True to grant the free charge, false to revoke it.</param>
        /// <returns>True unless the skill is destroyed or does not use charges.</returns>
        internal bool SetFreeCharge(bool hasFreeCharge)
        {
            if (IsDestroyed)
                return false;
            if (UseCharges == false)
                return false;

            HasFreeCharge = hasFreeCharge;
            return true;
        }

        /// <summary>
        /// Gets a component stored on the data entity of a skill.
        /// </summary>
        /// <typeparam name="T">Type of the component.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="component">Pointer to the component, or null if it was not found.</param>
        /// <returns>True if the skill has a data entity with the component.</returns>
        public static bool TryGetSkillData<T>(Frame frame, SkillRef skillRef, out T* component) where T : unmanaged, IComponent
        {
            if (skillRef.IsValid && frame.Unsafe.TryGetPointer(skillRef.Owner, out Skills* skills))
                return skills->TryGetSkillData(frame, skillRef, out component);

            component = default;
            return false;
        }

        /// <summary>
        /// Resets the skill to the initial state defined by its config and destroys its data entity.
        /// No <c>Deactivate</c> actions run and no events are raised.
        /// A skill with <see cref="AutoActivate"/> is not activated again.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        internal void Reset(Frame frame, EntityRef owner)
        {
            if (DataEntity.IsValid)
            {
                if (frame.Exists(DataEntity))
                {
                    frame.Destroy(DataEntity);
                }

                DataEntity = EntityRef.None;
            }

            SkillConfig config = frame.FindAsset<SkillConfig>(Config);

            SetDefaults(config);
        }

        /// <summary>
        /// Advances cooldown, charges, state and ticks of the skill. Called by <see cref="Skills.Update"/> every frame.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <remarks>
        /// The skill is not updated in the frame in which it entered the <c>Activating</c> or <c>Active</c> state.
        /// </remarks>
        internal void Update(Frame frame, EntityRef owner)
        {
            if (IsDestroyed)
                return;
            if (State != ESkillState.None && ActivationFrame == frame.Number)
                return;

            if (Charges >= MaxCharges)
            {
                ChargeTime = default;
            }

            if (State == ESkillState.None && RemainingCooldown <= 0 && Charges >= MaxCharges)
                return;

            SkillConfig  config  = frame.FindAsset<SkillConfig>(Config);
            SkillContext context = SkillContextPool.Get();

            fixed (Skill* skill = &this)
            {
                context.Initialize(frame, owner, config, skill);
            }

            if (RemainingCooldown > 0)
            {
                RemainingCooldown -= context.ScaledDeltaTime;
                if (RemainingCooldown <= 0)
                {
                    RemainingCooldown = 0;

                    context.Frame.Events.SkillRefreshed(Reference, context.Config);
                    context.Frame.Signals.SkillRefreshed(Reference);
                }
            }

            ProcessCharges(context);
            ProcessState(context);

            SkillContextPool.Return(context);
        }

        private void ProcessCharges(SkillContext context)
        {
            if (UseCharges == false)
                return;
            if (Charges >= MaxCharges)
                return;

            if (RechargeTime > 0)
            {
                ChargeTime += context.ScaledDeltaTime;

                if (ChargeTime >= RechargeTime)
                {
                    while (ChargeTime >= RechargeTime)
                    {
                        Charges += 1;
                        ChargeTime -= RechargeTime;
                    }

                    if (Charges > MaxCharges)
                    {
                        Charges = MaxCharges;
                    }

                    if (Charges == MaxCharges)
                    {
                        ChargeTime = default;
                    }

                    context.Frame.Events.SkillReplenished(Reference, context.Config, Charges);
                    context.Frame.Signals.SkillReplenished(Reference, Charges);
                }
            }
            else
            {
                Charges = MaxCharges;
                ChargeTime = default;

                context.Frame.Events.SkillReplenished(Reference, context.Config, Charges);
                context.Frame.Signals.SkillReplenished(Reference, Charges);
            }
        }

        private void ProcessState(SkillContext context)
        {
            if (State == ESkillState.None)
                return;

            Frame       frame  = context.Frame;
            SkillConfig config = context.Config;

            StateTime += context.ScaledDeltaTime;
            if (StateTime < StateDuration || StateDuration < 0)
            {
                if (State == ESkillState.Activating || State == ESkillState.Active)
                {
                    SkillResult result = config.CheckInterrupts(context);
                    if (result != SkillResult.Success)
                    {
                        if (State == ESkillState.Activating)
                        {
                            ProcessInterruption(context, result);
                        }
                        else
                        {
                            ProcessDeactivation(context, result);
                        }

                        return;
                    }
                }

                ProcessTick(context, false);
                return;
            }

            if (State == ESkillState.Activating)
            {
                context.SetActivationPass(true);

                SkillResult result = HasCharges ? config.CanActivate(context) : SkillResult.NoCharges;
                if (result == SkillResult.Success)
                {
                    RemainingCooldown = Cooldown;

                    if (HasFreeCharge)
                    {
                        HasFreeCharge = false;
                    }
                    else if (UseCharges)
                    {
                        Charges -= 1;
                    }

                    SetState(frame, ESkillState.Active, config.Duration, config.TickInterval, ComputeInitialTickTime(config));

                    frame.Events.SkillActivated(Reference, config);
                    frame.Signals.SkillActivated(Reference);

                    config.Activate(context);

                    context.SetActivationPass(false);

                    if (StateDuration == 0 && State == ESkillState.Active)
                    {
                        ProcessDeactivation(context, SkillResult.Success);

                        if (UseCharges && RechargeTime == 0 && Charges < MaxCharges && IsDestroyed == false)
                        {
                            Charges += 1;
                            ChargeTime = default;

                            frame.Events.SkillReplenished(Reference, config, Charges);
                            frame.Signals.SkillReplenished(Reference, Charges);
                        }
                    }
                }
                else
                {
                    context.SetActivationPass(false);

                    ProcessInterruption(context, result);
                }
            }
            else if (State == ESkillState.Active)
            {
                ProcessTick(context, true);

                if (State == ESkillState.Active && StateDuration >= 0 && StateTime >= StateDuration)
                {
                    ProcessDeactivation(context, SkillResult.Success);
                }
            }
            else
            {
                throw new ArgumentOutOfRangeException();
            }
        }

        private void ProcessTick(SkillContext context, bool isFinalTick)
        {
            if (State != ESkillState.Active)
                return;

            if (TickInterval < 0)
                return;

            if (TickInterval == 0)
            {
                context.Config.Tick(context);
            }
            else
            {
                FP deltaTime = context.ScaledDeltaTime;

                TickTime = FPMath.Min(TickTime, TickInterval) + deltaTime;

                while (TickInterval > 0 && TickTime >= TickInterval && State == ESkillState.Active)
                {
                    TickTime -= TickInterval;

                    context.Config.Tick(context);
                }

                if (isFinalTick && State == ESkillState.Active && StateDuration >= 0 && StateTime >= StateDuration)
                {
                    FP timeToNextTick = TickInterval - TickTime;
                    if (timeToNextTick < deltaTime * FP._0_50)
                    {
                        TickTime = default;

                        context.Config.Tick(context);
                    }
                }
            }
        }

        private void ProcessInterruption(SkillContext context, SkillResult result)
        {
            Frame       frame  = context.Frame;
            SkillConfig config = context.Config;

            SetState(frame, ESkillState.None);

            frame.Events.SkillInterrupted(Reference, config, result);
            frame.Signals.SkillInterrupted(Reference, result);
        }

        private void ProcessDeactivation(SkillContext context, SkillResult result)
        {
            Frame       frame  = context.Frame;
            SkillConfig config = context.Config;

            SetState(frame, ESkillState.Deactivating);

            config.Deactivate(context);

            SetState(frame, ESkillState.None);

            if (result != SkillResult.Success)
            {
                frame.Events.SkillInterrupted(Reference, config, result);
                frame.Signals.SkillInterrupted(Reference, result);
            }

            frame.Events.SkillDeactivated(Reference, config);
            frame.Signals.SkillDeactivated(Reference);
        }

        private SkillResult RefuseActivation(Frame frame, EntityRef owner, SkillResult result, SkillConfig config = null)
        {
            if (ReferenceEquals(config, null))
            {
                config = frame.FindAsset<SkillConfig>(Config);
            }

            frame.Events.SkillFailed(Reference, config, result);
            frame.Signals.SkillFailed(Reference, result);

            return result;
        }

        private bool IsOnGlobalCooldown(Frame frame, EntityRef owner)
        {
            if (UseGlobalCooldown == false)
                return false;

            return frame.Unsafe.GetPointer<Skills>(owner)->IsOnGlobalCooldown;
        }

        private void TriggerGlobalCooldown(Frame frame, EntityRef owner)
        {
            if (UseGlobalCooldown == false)
                return;

            frame.Unsafe.GetPointer<Skills>(owner)->TriggerGlobalCooldown(frame);
        }

        private static FP ComputeInitialTickTime(SkillConfig config)
        {
            return config.TickInterval * (FP._1 - FPMath.Clamp01(config.InitialTickOffset));
        }

        private void SetState(Frame frame, ESkillState state, FP stateDuration = default, FP tickInterval = default, FP initialTickTime = default)
        {
            State = state;

            if (state != ESkillState.Deactivating)
            {
                StateTime     = default;
                StateDuration = stateDuration;
                TickTime      = initialTickTime;
                TickInterval  = tickInterval;
            }

            if (state == ESkillState.Activating || state == ESkillState.Active)
            {
                ActivationFrame = frame.Number;
            }
            else if (state == ESkillState.None)
            {
                ActivationFrame = default;
            }

            if (state == ESkillState.None && HasPersistentData == false && DataEntity.IsValid)
            {
                if (frame.Exists(DataEntity))
                {
                    frame.Destroy(DataEntity);
                }

                DataEntity = EntityRef.None;
            }
        }

        private void SetDefaults(SkillConfig config)
        {
            Flags             = default;
            State             = ESkillState.None;
            StateTime         = default;
            StateDuration     = default;
            ActivationFrame   = default;
            TickTime          = default;
            TickInterval      = default;
            Cooldown          = FPMath.Max(0, config.Cooldown);
            RemainingCooldown = default;
            MaxCharges        = Math.Max(0, config.MaxCharges);
            Charges           = MaxCharges > 0 ? Math.Max(0, config.InitialCharges) : 0;
            RechargeTime      = FPMath.Max(0, config.RechargeTime);
            ChargeTime        = default;
            Group             = config.Group;
            GroupTakeover     = config.GroupTakeover;
            AutoActivate      = config.AutoActivate;
            UseGlobalCooldown = config.UseGlobalCooldown;
            HasPersistentData = config.HasPersistentData;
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
