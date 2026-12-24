namespace Quantum
{
    using Photon.Deterministic;
    using Quantum.Collections;
    using Quantum.Addons.Skills;

    /// <summary>
    /// Component that holds the skills of an entity. It is the entry point for querying, adding, activating and deactivating skills.
    /// </summary>
    /// <remarks>
    /// Query methods are public. Methods that modify skills are internal and therefore available to simulation code only.
    /// Skills added while the component is locked, for example from a skill action or from a signal raised by another skill, are created when the outermost operation finishes.
    /// </remarks>
    public unsafe partial struct Skills
    {
        /// <summary>
        /// Maximum number of passes over the pending skills in one deferred change. Remaining skills are dropped with an error, which stops skill configs that add each other endlessly.
        /// </summary>
        private const int MaxDeferredChangePasses = 16;

        /// <summary>
        /// True while the global cooldown is active.
        /// </summary>
        public bool IsOnGlobalCooldown => GlobalCooldown > 0;

        /// <summary>
        /// True while the skills are being updated by the <see cref="SkillSystem"/>.
        /// </summary>
        internal bool IsInUpdate { get => (Flags & (1 << 0)) != 0; private set => Flags = (byte)(value ? (Flags | (1 << 0)) : (Flags & ~(1 << 0))); }

        /// <summary>
        /// True while a skill operation is in progress.
        /// New skills are queued in the list of <see cref="Pending"/> skills and removed skills stay in the list of <see cref="Active"/> skills until the lock is released.
        /// </summary>
        internal bool IsLocked => LockDepth != 0;

        /// <summary>
        /// True if the component is initialized, which happens when it is added to an entity.
        /// </summary>
        private bool IsInitialized => Entity.IsValid;

        /// <summary>
        /// Starts the global cooldown with the duration returned by <see cref="SkillConfig.GetDefaultGlobalCooldown()"/>. A longer global cooldown that is already running is kept.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void TriggerGlobalCooldown(Frame frame)
        {
            GlobalCooldown = FPMath.Max(SkillConfig.GetDefaultGlobalCooldown(), GlobalCooldown);
        }

        /// <summary>
        /// Returns whether a skill exists at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <returns>True if the skill exists.</returns>
        public bool HasSkill(Frame frame, int skillIndex)
        {
            return TryGetSkill(frame, skillIndex, out Skill* skill);
        }

        /// <summary>
        /// Returns whether the skill with the given reference exists.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <returns>True if the skill exists.</returns>
        public bool HasSkill(Frame frame, SkillRef skillRef)
        {
            return TryGetSkill(frame, skillRef, out Skill* skill);
        }

        /// <summary>
        /// Returns whether any skill uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns>True if a skill with the given config was found.</returns>
        public bool HasSkill(Frame frame, AssetRef skillConfig)
        {
            return TryGetSkill(frame, skillConfig, out Skill* skill);
        }

        /// <summary>
        /// Returns whether any skill has a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>True if a skill with a config of that type was found.</returns>
        public bool HasSkill<T>(Frame frame)
        {
            return TryGetSkill<T>(frame, out Skill* skill);
        }

        /// <summary>
        /// Returns whether any skill in the given state has a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="state">State the skill must be in.</param>
        /// <returns>True if a skill with a config of that type was found in the given state.</returns>
        public bool HasSkill<T>(Frame frame, ESkillState state)
        {
            return TryGetSkill<T>(frame, state, out Skill* skill);
        }

        /// <summary>
        /// Gets the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public bool TryGetSkill(Frame frame, int skillIndex, out Skill* skill)
        {
            if (IsInitialized == false)
            {
                skill = default;
                return false;
            }

            if (skillIndex >= 0)
            {
                QList<Skill> skills = frame.ResolveList(Active);
                if (skillIndex < skills.Count)
                {
                    skill = skills.GetPointer(skillIndex);
                    if (skill->IsDestroyed == false)
                        return true;
                }
            }

            skill = default;
            return false;
        }

        /// <summary>
        /// Gets the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public bool TryGetSkill(Frame frame, SkillRef skillRef, out Skill* skill)
        {
            if (IsInitialized == false)
            {
                skill = default;
                return false;
            }

            if (skillRef.IsValid)
            {
                QList<Skill> skills = frame.ResolveList(Active);
                return SkillsUtility.TryGetSkill(skills, skillRef, out skill);
            }

            skill = default;
            return false;
        }

        /// <summary>
        /// Gets the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public bool TryGetSkill(Frame frame, AssetRef skillConfig, out Skill* skill)
        {
            if (IsInitialized == false)
            {
                skill = default;
                return false;
            }

            if (skillConfig.IsValid)
            {
                QList<Skill> skills = frame.ResolveList(Active);
                return SkillsUtility.TryGetSkill(skills, skillConfig, out skill);
            }

            skill = default;
            return false;
        }

        /// <summary>
        /// Gets the first skill with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public bool TryGetSkill<T>(Frame frame, out Skill* skill)
        {
            if (IsInitialized == false)
            {
                skill = default;
                return false;
            }

            QList<Skill> skills = frame.ResolveList(Active);
            return SkillsUtility.TryGetSkill<T>(skills, frame, out skill);
        }

        /// <summary>
        /// Gets the first skill with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns>True if the skill was found.</returns>
        public bool TryGetSkill<T>(Frame frame, out Skill* skill, out T skillConfig)
        {
            if (IsInitialized == false)
            {
                skill       = default;
                skillConfig = default;

                return false;
            }

            QList<Skill> skills = frame.ResolveList(Active);
            return SkillsUtility.TryGetSkill(skills, frame, out skill, out skillConfig);
        }

        /// <summary>
        /// Gets the first skill in the given state with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="state">State the skill must be in.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <returns>True if the skill was found.</returns>
        public bool TryGetSkill<T>(Frame frame, ESkillState state, out Skill* skill)
        {
            if (IsInitialized == false)
            {
                skill = default;
                return false;
            }

            QList<Skill> skills = frame.ResolveList(Active);
            return SkillsUtility.TryGetSkill<T>(skills, frame, state, out skill);
        }

        /// <summary>
        /// Gets the first skill in the given state with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="state">State the skill must be in.</param>
        /// <param name="skill">Pointer to the skill, or null if the skill was not found.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns>True if the skill was found.</returns>
        public bool TryGetSkill<T>(Frame frame, ESkillState state, out Skill* skill, out T skillConfig)
        {
            if (IsInitialized == false)
            {
                skill       = default;
                skillConfig = default;

                return false;
            }

            QList<Skill> skills = frame.ResolveList(Active);
            return SkillsUtility.TryGetSkill(skills, frame, state, out skill, out skillConfig);
        }

        /// <summary>
        /// Gets a component stored on the data entity of a skill.
        /// </summary>
        /// <typeparam name="T">Type of the component.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="component">Pointer to the component, or null if it was not found.</param>
        /// <returns>True if the skill has a data entity with the component.</returns>
        public bool TryGetSkillData<T>(Frame frame, SkillRef skillRef, out T* component) where T : unmanaged, IComponent
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill) == false || skill->DataEntity.IsValid == false || frame.Exists(skill->DataEntity) == false)
            {
                component = default;
                return false;
            }

            return frame.Unsafe.TryGetPointer(skill->DataEntity, out component);
        }

        /// <summary>
        /// Gets a component stored on the data entity of a skill. The data entity and the component are created if they do not exist.
        /// </summary>
        /// <typeparam name="T">Type of the component.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <returns>Pointer to the component, or null if the skill was not found.</returns>
        /// <remarks>
        /// The data entity is destroyed when the skill returns to the idle state, unless the skill has <see cref="SkillConfig.HasPersistentData"/> set.
        /// Data added to an idle skill stays and may be used in the following activation.
        /// </remarks>
        internal T* GetOrAddSkillData<T>(Frame frame, SkillRef skillRef) where T : unmanaged, IComponent
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill) == false)
                return default;

            if (skill->DataEntity.IsValid == false || frame.Exists(skill->DataEntity) == false)
            {
                skill->DataEntity = frame.Create();
            }

            frame.AddOrGet(skill->DataEntity, out T* component);
            return component;
        }

        /// <summary>
        /// Adds a new skill.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="activate">Activates the skill right after it is added. Skills with <see cref="SkillConfig.AutoActivate"/> are activated regardless of this value.</param>
        /// <param name="skillIndex">Index in the list of <see cref="Active"/> skills the skill is inserted at. A negative or out of range value appends the skill.</param>
        /// <returns>Reference of the new skill.</returns>
        /// <remarks>
        /// While the component is locked the skill is queued and created when the outermost operation finishes. The returned reference is final, but the skill cannot be found until then.
        /// If the component is not initialized, for example while its entity is being destroyed, nothing is added and <see cref="SkillRef.None"/> is returned.
        /// </remarks>
        /// <exception cref="System.ArgumentException">The config asset was not found.</exception>
        internal SkillRef AddSkill(Frame frame, AssetRef skillConfig, bool activate = false, int skillIndex = -1)
        {
            return CreateSkill(frame, skillConfig, activate, skillIndex, true);
        }

        /// <summary>
        /// Replaces the skill at the given index with a new skill.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill to replace in the list of <see cref="Active"/> skills.</param>
        /// <param name="skillConfig">Config of the new skill.</param>
        /// <param name="activate">Activates the new skill right after it is created. Skills with <see cref="SkillConfig.AutoActivate"/> are activated regardless of this value.</param>
        /// <returns>Reference of the new skill, or <see cref="SkillRef.None"/> if the skill to replace was not found or is not idle.</returns>
        /// <remarks>
        /// Only an idle skill can be replaced. To replace an activating or active skill, deactivate it first.
        /// The reference of the replaced skill no longer resolves.
        /// </remarks>
        /// <exception cref="System.ArgumentException">The config asset was not found.</exception>
        internal SkillRef ReplaceSkill(Frame frame, int skillIndex, AssetRef skillConfig, bool activate = false)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return ReplaceSkill(frame, skill, skillConfig, activate);
            }

            return SkillRef.None;
        }

        /// <summary>
        /// Replaces a skill with a new skill that takes over its index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill to replace.</param>
        /// <param name="skillConfig">Config of the new skill.</param>
        /// <param name="activate">Activates the new skill right after it is created. Skills with <see cref="SkillConfig.AutoActivate"/> are activated regardless of this value.</param>
        /// <returns>Reference of the new skill, or <see cref="SkillRef.None"/> if the skill to replace was not found or is not idle.</returns>
        /// <remarks>
        /// Only an idle skill can be replaced. To replace an activating or active skill, deactivate it first.
        /// The reference of the replaced skill no longer resolves.
        /// </remarks>
        /// <exception cref="System.ArgumentException">The config asset was not found.</exception>
        internal SkillRef ReplaceSkill(Frame frame, SkillRef skillRef, AssetRef skillConfig, bool activate = false)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return ReplaceSkill(frame, skill, skillConfig, activate);
            }

            return SkillRef.None;
        }

        /// <summary>
        /// Replaces the first skill that uses the given config with a new skill that takes over its index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="currentSkillConfig">Config of the skill to replace.</param>
        /// <param name="skillConfig">Config of the new skill.</param>
        /// <param name="activate">Activates the new skill right after it is created. Skills with <see cref="SkillConfig.AutoActivate"/> are activated regardless of this value.</param>
        /// <returns>Reference of the new skill, or <see cref="SkillRef.None"/> if the skill to replace was not found or is not idle.</returns>
        /// <remarks>
        /// Only an idle skill can be replaced. To replace an activating or active skill, deactivate it first.
        /// The reference of the replaced skill no longer resolves.
        /// </remarks>
        /// <exception cref="System.ArgumentException">The config asset was not found.</exception>
        internal SkillRef ReplaceSkill(Frame frame, AssetRef currentSkillConfig, AssetRef skillConfig, bool activate = false)
        {
            if (TryGetSkill(frame, currentSkillConfig, out Skill* skill))
            {
                return ReplaceSkill(frame, skill, skillConfig, activate);
            }

            return SkillRef.None;
        }

        /// <summary>
        /// Removes the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <returns>True if the skill was found and removed.</returns>
        /// <remarks>
        /// An activating or active skill is deactivated first.
        /// Removing a skill shifts the index of all skills behind it.
        /// While the component is locked the skill stays in the list of <see cref="Active"/> skills, flagged with <see cref="Skill.IsDestroyed"/>, until the outermost operation finishes.
        /// </remarks>
        internal bool RemoveSkill(Frame frame, int skillIndex)
        {
            if (IsInitialized == false)
                return false;

            if (skillIndex < 0)
                return false;

            QList<Skill> skills = frame.ResolveList(Active);
            if (skillIndex >= skills.Count)
                return false;

            Skill* skill = skills.GetPointer(skillIndex);
            if (skill->IsDestroyed == false)
            {
                return RemoveSkill(frame, skill);
            }

            return false;
        }

        /// <summary>
        /// Removes the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <returns>True if the skill was found and removed.</returns>
        /// <remarks>
        /// An activating or active skill is deactivated first.
        /// Removing a skill shifts the index of all skills behind it.
        /// While the component is locked the skill stays in the list of <see cref="Active"/> skills, flagged with <see cref="Skill.IsDestroyed"/>, until the outermost operation finishes.
        /// </remarks>
        internal bool RemoveSkill(Frame frame, SkillRef skillRef)
        {
            if (IsInitialized == false)
                return false;

            if (skillRef.IsValid == false)
                return false;

            QList<Skill> skills = frame.ResolveList(Active);
            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* skill = skills.GetPointer(i);
                if (skill->Reference == skillRef && skill->IsDestroyed == false)
                {
                    return RemoveSkill(frame, skill);
                }
            }

            return false;
        }

        /// <summary>
        /// Removes the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns>True if the skill was found and removed.</returns>
        /// <remarks>
        /// An activating or active skill is deactivated first.
        /// Removing a skill shifts the index of all skills behind it.
        /// While the component is locked the skill stays in the list of <see cref="Active"/> skills, flagged with <see cref="Skill.IsDestroyed"/>, until the outermost operation finishes.
        /// </remarks>
        internal bool RemoveSkill(Frame frame, AssetRef skillConfig)
        {
            if (IsInitialized == false)
                return false;

            if (skillConfig.IsValid == false)
                return false;

            QList<Skill> skills = frame.ResolveList(Active);
            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* skill = skills.GetPointer(i);
                if (skill->Config == skillConfig && skill->IsDestroyed == false)
                {
                    return RemoveSkill(frame, skill);
                }
            }

            return false;
        }

        /// <summary>
        /// Removes all skills with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>True if at least one skill was removed.</returns>
        internal bool RemoveSkills<T>(Frame frame)
        {
            if (IsInitialized == false)
                return false;

            LockDepth += 1;

            try
            {
                bool result = false;

                QListPtr<Skill> active = Active;

                QList<Skill> skills = frame.ResolveList(active);
                for (int i = skills.Count - 1; i >= 0; --i)
                {
                    Skill* skill = skills.GetPointer(i);
                    if (skill->IsDestroyed)
                        continue;

                    SkillConfig config = frame.FindAsset<SkillConfig>(skill->Config);
                    if (config is not T)
                        continue;

                    result |= RemoveSkill(frame, skill);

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
        /// Returns whether any skill is active.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="isActivating">Also accepts skills that are activating.</param>
        /// <returns>True if at least one skill is active.</returns>
        public bool IsAnySkillActive(Frame frame, bool isActivating = false)
        {
            if (IsInitialized == false)
                return false;

            QList<Skill> skills = frame.ResolveList(Active);
            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* skill = skills.GetPointer(i);
                if (skill->State == ESkillState.Active)
                    return true;
                if (isActivating && skill->State == ESkillState.Activating)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Returns whether any skill with a config of type <typeparamref name="T"/> is active.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="isActivating">Also accepts skills that are activating.</param>
        /// <returns>True if at least one skill with a config of that type is active.</returns>
        public bool IsAnySkillActive<T>(Frame frame, bool isActivating = false)
        {
            if (IsInitialized == false)
                return false;

            QList<Skill> skills = frame.ResolveList(Active);
            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* candidate = skills.GetPointer(i);
                if (candidate->State == ESkillState.Active || (isActivating && candidate->State == ESkillState.Activating))
                {
                    SkillConfig config = frame.FindAsset<SkillConfig>(candidate->Config);
                    if (config is T)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns whether the skill at the given index is active.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="isActivating">Also accepts a skill that is activating.</param>
        /// <returns>True if the skill was found and is active.</returns>
        public bool IsSkillActive(Frame frame, int skillIndex, bool isActivating = false)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                if (skill->State == ESkillState.Active)
                    return true;
                if (isActivating && skill->State == ESkillState.Activating)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Returns whether the skill with the given reference is active.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="isActivating">Also accepts a skill that is activating.</param>
        /// <returns>True if the skill was found and is active.</returns>
        public bool IsSkillActive(Frame frame, SkillRef skillRef, bool isActivating = false)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                if (skill->State == ESkillState.Active)
                    return true;
                if (isActivating && skill->State == ESkillState.Activating)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Returns whether the first skill that uses the given config is active.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="isActivating">Also accepts a skill that is activating.</param>
        /// <returns>True if the skill was found and is active.</returns>
        public bool IsSkillActive(Frame frame, AssetRef skillConfig, bool isActivating = false)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                if (skill->State == ESkillState.Active)
                    return true;
                if (isActivating && skill->State == ESkillState.Activating)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Checks whether the skill at the given index can be activated. The skill is not modified and no events are raised.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="isPreviewQuery">Marks the check as a preview, for example to show availability in the UI. Conditions read the value from <see cref="SkillContext.IsPreviewQuery"/>.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill can be activated, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the result of the first check that failed.</returns>
        /// <remarks>
        /// Only the conditions checked when the skill is triggered are evaluated, not those checked when the skill becomes active.
        /// </remarks>
        public SkillResult CanActivateSkill(Frame frame, int skillIndex, bool isPreviewQuery = false)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return CanActivateSkill(frame, skill, isPreviewQuery);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Checks whether the skill with the given reference can be activated. The skill is not modified and no events are raised.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="isPreviewQuery">Marks the check as a preview, for example to show availability in the UI. Conditions read the value from <see cref="SkillContext.IsPreviewQuery"/>.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill can be activated, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the result of the first check that failed.</returns>
        /// <remarks>
        /// Only the conditions checked when the skill is triggered are evaluated, not those checked when the skill becomes active.
        /// </remarks>
        public SkillResult CanActivateSkill(Frame frame, SkillRef skillRef, bool isPreviewQuery = false)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return CanActivateSkill(frame, skill, isPreviewQuery);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Checks whether the first skill that uses the given config can be activated. The skill is not modified and no events are raised.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="isPreviewQuery">Marks the check as a preview, for example to show availability in the UI. Conditions read the value from <see cref="SkillContext.IsPreviewQuery"/>.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill can be activated, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the result of the first check that failed.</returns>
        /// <remarks>
        /// Only the conditions checked when the skill is triggered are evaluated, not those checked when the skill becomes active.
        /// </remarks>
        public SkillResult CanActivateSkill(Frame frame, AssetRef skillConfig, bool isPreviewQuery = false)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return CanActivateSkill(frame, skill, isPreviewQuery);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Checks whether the first skill with a config of type <typeparamref name="T"/> can be activated. The skill is not modified and no events are raised.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="isPreviewQuery">Marks the check as a preview, for example to show availability in the UI. Conditions read the value from <see cref="SkillContext.IsPreviewQuery"/>.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill can be activated, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the result of the first check that failed.</returns>
        /// <remarks>
        /// Only the conditions checked when the skill is triggered are evaluated, not those checked when the skill becomes active.
        /// Only idle skills are considered.
        /// </remarks>
        public SkillResult CanActivateSkill<T>(Frame frame, bool isPreviewQuery = false)
        {
            if (TryGetSkill<T>(frame, ESkillState.None, out Skill* skill))
            {
                return CanActivateSkill(frame, skill, isPreviewQuery);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Activates the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill was triggered and not interrupted, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the reason it failed or was interrupted.</returns>
        /// <remarks>
        /// A successful call triggers the skill. The skill becomes active in the same call if <see cref="SkillConfig.ActivationTime"/> is 0, otherwise after the activation time elapses.
        /// An activation that fails before the skill is triggered raises the <c>SkillFailed</c> event and signal.
        /// If the skill is not found, the call returns <see cref="SkillResult.MissingSkill"/> and nothing is raised.
        /// The conditions of the skill are checked twice, before it is triggered and before it becomes active. With no activation time both checks run in the same call.
        /// If the second check fails, for example because a <c>Trigger</c> action changed something a condition depends on, the skill is interrupted.
        /// The call then returns the result of the failed check and the <c>SkillInterrupted</c> event and signal are raised.
        /// If the skill belongs to a group and another skill of the group is activating or active, either the activation fails or those skills are deactivated first, depending on <see cref="SkillConfig.GroupTakeover"/>.
        /// </remarks>
        internal SkillResult ActivateSkill(Frame frame, int skillIndex)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return ActivateSkill(frame, skill);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Activates the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill was triggered and not interrupted, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the reason it failed or was interrupted.</returns>
        /// <remarks>
        /// A successful call triggers the skill. The skill becomes active in the same call if <see cref="SkillConfig.ActivationTime"/> is 0, otherwise after the activation time elapses.
        /// An activation that fails before the skill is triggered raises the <c>SkillFailed</c> event and signal.
        /// If the skill is not found, the call returns <see cref="SkillResult.MissingSkill"/> and nothing is raised.
        /// The conditions of the skill are checked twice, before it is triggered and before it becomes active. With no activation time both checks run in the same call.
        /// If the second check fails, for example because a <c>Trigger</c> action changed something a condition depends on, the skill is interrupted.
        /// The call then returns the result of the failed check and the <c>SkillInterrupted</c> event and signal are raised.
        /// If the skill belongs to a group and another skill of the group is activating or active, either the activation fails or those skills are deactivated first, depending on <see cref="SkillConfig.GroupTakeover"/>.
        /// </remarks>
        internal SkillResult ActivateSkill(Frame frame, SkillRef skillRef)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return ActivateSkill(frame, skill);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Activates the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill was triggered and not interrupted, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the reason it failed or was interrupted.</returns>
        /// <remarks>
        /// A successful call triggers the skill. The skill becomes active in the same call if <see cref="SkillConfig.ActivationTime"/> is 0, otherwise after the activation time elapses.
        /// An activation that fails before the skill is triggered raises the <c>SkillFailed</c> event and signal.
        /// If the skill is not found, the call returns <see cref="SkillResult.MissingSkill"/> and nothing is raised.
        /// The conditions of the skill are checked twice, before it is triggered and before it becomes active. With no activation time both checks run in the same call.
        /// If the second check fails, for example because a <c>Trigger</c> action changed something a condition depends on, the skill is interrupted.
        /// The call then returns the result of the failed check and the <c>SkillInterrupted</c> event and signal are raised.
        /// If the skill belongs to a group and another skill of the group is activating or active, either the activation fails or those skills are deactivated first, depending on <see cref="SkillConfig.GroupTakeover"/>.
        /// </remarks>
        internal SkillResult ActivateSkill(Frame frame, AssetRef skillConfig)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return ActivateSkill(frame, skill);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Activates the first skill with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns><see cref="SkillResult.Success"/> if the skill was triggered and not interrupted, <see cref="SkillResult.MissingSkill"/> if it was not found, otherwise the reason it failed or was interrupted.</returns>
        /// <remarks>
        /// A successful call triggers the skill. The skill becomes active in the same call if <see cref="SkillConfig.ActivationTime"/> is 0, otherwise after the activation time elapses.
        /// An activation that fails before the skill is triggered raises the <c>SkillFailed</c> event and signal.
        /// If the skill is not found, the call returns <see cref="SkillResult.MissingSkill"/> and nothing is raised.
        /// The conditions of the skill are checked twice, before it is triggered and before it becomes active. With no activation time both checks run in the same call.
        /// If the second check fails, for example because a <c>Trigger</c> action changed something a condition depends on, the skill is interrupted.
        /// The call then returns the result of the failed check and the <c>SkillInterrupted</c> event and signal are raised.
        /// If the skill belongs to a group and another skill of the group is activating or active, either the activation fails or those skills are deactivated first, depending on <see cref="SkillConfig.GroupTakeover"/>.
        /// Only idle skills are considered.
        /// </remarks>
        internal SkillResult ActivateSkill<T>(Frame frame)
        {
            if (TryGetSkill<T>(frame, ESkillState.None, out Skill* skill))
            {
                return ActivateSkill(frame, skill);
            }

            return SkillResult.MissingSkill;
        }

        /// <summary>
        /// Deactivates the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="result">Reason of the deactivation. An activating skill is always reported as interrupted, an active skill only if the value is not <see cref="SkillResult.Success"/>.</param>
        /// <returns>True if the skill was activating or active and has been deactivated.</returns>
        /// <remarks>
        /// An activating skill is interrupted: it raises only the <c>SkillInterrupted</c> event and signal and no <c>Deactivate</c> actions run.
        /// An already active skill runs its <c>Deactivate</c> actions and raises <c>SkillDeactivated</c>, preceded by <c>SkillInterrupted</c> if <paramref name="result"/> is not <see cref="SkillResult.Success"/>.
        /// </remarks>
        internal bool DeactivateSkill(Frame frame, int skillIndex, SkillResult result = default)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return DeactivateSkill(frame, skill, result);
            }

            return false;
        }

        /// <summary>
        /// Deactivates the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="result">Reason of the deactivation. An activating skill is always reported as interrupted, an active skill only if the value is not <see cref="SkillResult.Success"/>.</param>
        /// <returns>True if the skill was activating or active and has been deactivated.</returns>
        /// <remarks>
        /// An activating skill is interrupted: it raises only the <c>SkillInterrupted</c> event and signal and no <c>Deactivate</c> actions run.
        /// An already active skill runs its <c>Deactivate</c> actions and raises <c>SkillDeactivated</c>, preceded by <c>SkillInterrupted</c> if <paramref name="result"/> is not <see cref="SkillResult.Success"/>.
        /// </remarks>
        internal bool DeactivateSkill(Frame frame, SkillRef skillRef, SkillResult result = default)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return DeactivateSkill(frame, skill, result);
            }

            return false;
        }

        /// <summary>
        /// Deactivates the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="result">Reason of the deactivation. An activating skill is always reported as interrupted, an active skill only if the value is not <see cref="SkillResult.Success"/>.</param>
        /// <returns>True if the skill was activating or active and has been deactivated.</returns>
        /// <remarks>
        /// An activating skill is interrupted: it raises only the <c>SkillInterrupted</c> event and signal and no <c>Deactivate</c> actions run.
        /// An already active skill runs its <c>Deactivate</c> actions and raises <c>SkillDeactivated</c>, preceded by <c>SkillInterrupted</c> if <paramref name="result"/> is not <see cref="SkillResult.Success"/>.
        /// </remarks>
        internal bool DeactivateSkill(Frame frame, AssetRef skillConfig, SkillResult result = default)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return DeactivateSkill(frame, skill, result);
            }

            return false;
        }

        /// <summary>
        /// Deactivates all activating and active skills of the given group.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillGroup">Group of the skills, see <see cref="SkillConfig.Group"/>.</param>
        /// <param name="result">Reason of the deactivation. An activating skill is always reported as interrupted, an active skill only if the value is not <see cref="SkillResult.Success"/>.</param>
        /// <returns>True if at least one skill has been deactivated.</returns>
        /// <exception cref="System.ArgumentException">The group is 0 or negative.</exception>
        internal bool DeactivateSkills(Frame frame, int skillGroup, SkillResult result = default)
        {
            if (IsInitialized == false)
                return false;

            if (skillGroup <= 0)
                throw new System.ArgumentException($"Invalid skill group ({skillGroup})");

            LockDepth += 1;

            try
            {
                bool isDeactivated = DeactivateSkillsInGroup(frame, skillGroup, result);

                ApplyDeferredChanges(frame);

                return isDeactivated;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        /// <summary>
        /// Deactivates all activating and active skills with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="result">Reason of the deactivation. An activating skill is always reported as interrupted, an active skill only if the value is not <see cref="SkillResult.Success"/>.</param>
        /// <returns>True if at least one skill has been deactivated.</returns>
        internal bool DeactivateSkills<T>(Frame frame, SkillResult result = default)
        {
            if (IsInitialized == false)
                return false;

            LockDepth += 1;

            try
            {
                bool isDeactivated = false;

                QListPtr<Skill> active = Active;

                QList<Skill> skills = frame.ResolveList(active);
                for (int i = skills.Count - 1; i >= 0; --i)
                {
                    Skill* skill = skills.GetPointer(i);
                    if (skill->IsDestroyed)
                        continue;
                    if (skill->State == ESkillState.None)
                        continue;

                    SkillConfig config = frame.FindAsset<SkillConfig>(skill->Config);
                    if (config is not T)
                        continue;

                    isDeactivated |= DeactivateSkill(frame, skill, result);

                    if (Active != active)
                        break;
                }

                ApplyDeferredChanges(frame);

                return isDeactivated;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        /// <summary>
        /// Deactivates all activating and active skills.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="result">Reason of the deactivation. An activating skill is always reported as interrupted, an active skill only if the value is not <see cref="SkillResult.Success"/>.</param>
        internal void DeactivateAllSkills(Frame frame, SkillResult result = default)
        {
            if (IsInitialized == false)
                return;

            LockDepth += 1;

            try
            {
                QListPtr<Skill> active = Active;

                QList<Skill> skills = frame.ResolveList(active);
                for (int i = skills.Count - 1; i >= 0; --i)
                {
                    Skill* skill = skills.GetPointer(i);
                    DeactivateSkill(frame, skill, result);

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
        /// Finishes the cooldown of the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <returns>True if the cooldown of the skill has been finished.</returns>
        /// <remarks>
        /// The <c>SkillRefreshed</c> event and signal are raised if the skill was on cooldown.
        /// A skill that is not on cooldown counts as finished as well and the call returns true.
        /// </remarks>
        internal bool FinishCooldown(Frame frame, int skillIndex)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return skill->FinishCooldown(frame, Entity);
            }

            return false;
        }

        /// <summary>
        /// Finishes the cooldown of the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <returns>True if the cooldown of the skill has been finished.</returns>
        /// <remarks>
        /// The <c>SkillRefreshed</c> event and signal are raised if the skill was on cooldown.
        /// A skill that is not on cooldown counts as finished as well and the call returns true.
        /// </remarks>
        internal bool FinishCooldown(Frame frame, SkillRef skillRef)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return skill->FinishCooldown(frame, Entity);
            }

            return false;
        }

        /// <summary>
        /// Finishes the cooldown of the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <returns>True if the cooldown of the skill has been finished.</returns>
        /// <remarks>
        /// The <c>SkillRefreshed</c> event and signal are raised if the skill was on cooldown.
        /// A skill that is not on cooldown counts as finished as well and the call returns true.
        /// </remarks>
        internal bool FinishCooldown(Frame frame, AssetRef skillConfig)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return skill->FinishCooldown(frame, Entity);
            }

            return false;
        }

        /// <summary>
        /// Finishes the cooldown of all skills with a config of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">Type of the skill config, either a class derived from <see cref="SkillConfig"/> or an interface it implements.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>True if the cooldown of at least one skill has been finished.</returns>
        /// <remarks>
        /// The <c>SkillRefreshed</c> event and signal are raised for each skill that was on cooldown.
        /// A skill that is not on cooldown counts as finished as well.
        /// </remarks>
        internal bool FinishCooldowns<T>(Frame frame)
        {
            if (IsInitialized == false)
                return false;

            LockDepth += 1;

            try
            {
                bool result = false;

                QListPtr<Skill> active = Active;

                QList<Skill> skills = frame.ResolveList(active);
                for (int i = skills.Count - 1; i >= 0; --i)
                {
                    Skill* skill = skills.GetPointer(i);
                    if (skill->IsDestroyed)
                        continue;

                    SkillConfig config = frame.FindAsset<SkillConfig>(skill->Config);
                    if (config is not T)
                        continue;

                    result |= skill->FinishCooldown(frame, Entity);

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
        /// Finishes the cooldown of all skills.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="finishGlobalCooldown">Also finishes the global cooldown.</param>
        internal void FinishAllCooldowns(Frame frame, bool finishGlobalCooldown = false)
        {
            if (IsInitialized == false)
                return;

            LockDepth += 1;

            try
            {
                if (finishGlobalCooldown)
                {
                    GlobalCooldown = default;
                }

                QListPtr<Skill> active = Active;

                QList<Skill> skills = frame.ResolveList(active);
                for (int i = skills.Count - 1; i >= 0; --i)
                {
                    Skill* skill = skills.GetPointer(i);
                    skill->FinishCooldown(frame, Entity);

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
        /// Sets the remaining cooldown of the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="cooldown">Remaining cooldown in seconds. A value of 0 or less finishes the cooldown.</param>
        /// <returns>True if the cooldown of the skill has been set.</returns>
        /// <remarks>
        /// A value of 0 or less raises the <c>SkillRefreshed</c> event and signal if the skill was on cooldown.
        /// </remarks>
        internal bool SetCooldown(Frame frame, int skillIndex, FP cooldown)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return skill->SetCooldown(frame, Entity, cooldown);
            }

            return false;
        }

        /// <summary>
        /// Sets the remaining cooldown of the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="cooldown">Remaining cooldown in seconds. A value of 0 or less finishes the cooldown.</param>
        /// <returns>True if the cooldown of the skill has been set.</returns>
        /// <remarks>
        /// A value of 0 or less raises the <c>SkillRefreshed</c> event and signal if the skill was on cooldown.
        /// </remarks>
        internal bool SetCooldown(Frame frame, SkillRef skillRef, FP cooldown)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return skill->SetCooldown(frame, Entity, cooldown);
            }

            return false;
        }

        /// <summary>
        /// Sets the remaining cooldown of the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="cooldown">Remaining cooldown in seconds. A value of 0 or less finishes the cooldown.</param>
        /// <returns>True if the cooldown of the skill has been set.</returns>
        /// <remarks>
        /// A value of 0 or less raises the <c>SkillRefreshed</c> event and signal if the skill was on cooldown.
        /// </remarks>
        internal bool SetCooldown(Frame frame, AssetRef skillConfig, FP cooldown)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return skill->SetCooldown(frame, Entity, cooldown);
            }

            return false;
        }

        /// <summary>
        /// Sets the charges of the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="charges">New number of charges. Negative values are clamped to 0, values above <see cref="Skill.MaxCharges"/> are kept.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True if the charges of the skill have been set.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if the number of charges increased.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool SetCharges(Frame frame, int skillIndex, int charges, bool resetChargeTime)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return skill->SetCharges(frame, Entity, charges, resetChargeTime);
            }

            return false;
        }

        /// <summary>
        /// Sets the charges of the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="charges">New number of charges. Negative values are clamped to 0, values above <see cref="Skill.MaxCharges"/> are kept.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True if the charges of the skill have been set.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if the number of charges increased.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool SetCharges(Frame frame, SkillRef skillRef, int charges, bool resetChargeTime)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return skill->SetCharges(frame, Entity, charges, resetChargeTime);
            }

            return false;
        }

        /// <summary>
        /// Sets the charges of the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="charges">New number of charges. Negative values are clamped to 0, values above <see cref="Skill.MaxCharges"/> are kept.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True if the charges of the skill have been set.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if the number of charges increased.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool SetCharges(Frame frame, AssetRef skillConfig, int charges, bool resetChargeTime)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return skill->SetCharges(frame, Entity, charges, resetChargeTime);
            }

            return false;
        }

        /// <summary>
        /// Adds charges to the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="charges">Number of charges to add. A negative value removes charges. The result is clamped to 0 but not to <see cref="Skill.MaxCharges"/>.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True if the charges have been added to the skill.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if <paramref name="charges"/> is positive.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool AddCharges(Frame frame, int skillIndex, int charges, bool resetChargeTime)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return skill->AddCharges(frame, Entity, charges, resetChargeTime);
            }

            return false;
        }

        /// <summary>
        /// Adds charges to the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="charges">Number of charges to add. A negative value removes charges. The result is clamped to 0 but not to <see cref="Skill.MaxCharges"/>.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True if the charges have been added to the skill.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if <paramref name="charges"/> is positive.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool AddCharges(Frame frame, SkillRef skillRef, int charges, bool resetChargeTime)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return skill->AddCharges(frame, Entity, charges, resetChargeTime);
            }

            return false;
        }

        /// <summary>
        /// Adds charges to the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="charges">Number of charges to add. A negative value removes charges. The result is clamped to 0 but not to <see cref="Skill.MaxCharges"/>.</param>
        /// <param name="resetChargeTime">Restarts the progress towards the next charge.</param>
        /// <returns>True if the charges have been added to the skill.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if <paramref name="charges"/> is positive.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool AddCharges(Frame frame, AssetRef skillConfig, int charges, bool resetChargeTime)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return skill->AddCharges(frame, Entity, charges, resetChargeTime);
            }

            return false;
        }

        /// <summary>
        /// Resets the charges of the skill at the given index to <see cref="SkillConfig.InitialCharges"/> and restarts the progress towards the next charge.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="setMaxCharges">Sets the charges to <see cref="Skill.MaxCharges"/> instead.</param>
        /// <returns>True if the charges of the skill have been reset.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if the number of charges increased.
        /// A skill that already has that number of charges counts as reset as well and the call returns true.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool ResetCharges(Frame frame, int skillIndex, bool setMaxCharges = false)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return skill->ResetCharges(frame, Entity, setMaxCharges);
            }

            return false;
        }

        /// <summary>
        /// Resets the charges of the skill with the given reference to <see cref="SkillConfig.InitialCharges"/> and restarts the progress towards the next charge.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="setMaxCharges">Sets the charges to <see cref="Skill.MaxCharges"/> instead.</param>
        /// <returns>True if the charges of the skill have been reset.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if the number of charges increased.
        /// A skill that already has that number of charges counts as reset as well and the call returns true.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool ResetCharges(Frame frame, SkillRef skillRef, bool setMaxCharges = false)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return skill->ResetCharges(frame, Entity, setMaxCharges);
            }

            return false;
        }

        /// <summary>
        /// Resets the charges of the first skill that uses the given config to <see cref="SkillConfig.InitialCharges"/> and restarts the progress towards the next charge.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="setMaxCharges">Sets the charges to <see cref="Skill.MaxCharges"/> instead.</param>
        /// <returns>True if the charges of the skill have been reset.</returns>
        /// <remarks>
        /// The <c>SkillReplenished</c> event and signal are raised if the number of charges increased.
        /// A skill that already has that number of charges counts as reset as well and the call returns true.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool ResetCharges(Frame frame, AssetRef skillConfig, bool setMaxCharges = false)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return skill->ResetCharges(frame, Entity, setMaxCharges);
            }

            return false;
        }

        /// <summary>
        /// Grants or revokes a free charge of the skill at the given index.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillIndex">Index of the skill in the list of <see cref="Active"/> skills.</param>
        /// <param name="hasFreeCharge">True to grant the free charge, false to revoke it.</param>
        /// <returns>True if the free charge of the skill has been set.</returns>
        /// <remarks>
        /// With a free charge the next activation spends no charge and is possible even without charges. The free charge is used up when the skill becomes active.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool SetFreeCharge(Frame frame, int skillIndex, bool hasFreeCharge)
        {
            if (TryGetSkill(frame, skillIndex, out Skill* skill))
            {
                return skill->SetFreeCharge(hasFreeCharge);
            }

            return false;
        }

        /// <summary>
        /// Grants or revokes a free charge of the skill with the given reference.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="hasFreeCharge">True to grant the free charge, false to revoke it.</param>
        /// <returns>True if the free charge of the skill has been set.</returns>
        /// <remarks>
        /// With a free charge the next activation spends no charge and is possible even without charges. The free charge is used up when the skill becomes active.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool SetFreeCharge(Frame frame, SkillRef skillRef, bool hasFreeCharge)
        {
            if (TryGetSkill(frame, skillRef, out Skill* skill))
            {
                return skill->SetFreeCharge(hasFreeCharge);
            }

            return false;
        }

        /// <summary>
        /// Grants or revokes a free charge of the first skill that uses the given config.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="hasFreeCharge">True to grant the free charge, false to revoke it.</param>
        /// <returns>True if the free charge of the skill has been set.</returns>
        /// <remarks>
        /// With a free charge the next activation spends no charge and is possible even without charges. The free charge is used up when the skill becomes active.
        /// A skill that does not use charges is left unchanged and the call returns false.
        /// </remarks>
        internal bool SetFreeCharge(Frame frame, AssetRef skillConfig, bool hasFreeCharge)
        {
            if (TryGetSkill(frame, skillConfig, out Skill* skill))
            {
                return skill->SetFreeCharge(hasFreeCharge);
            }

            return false;
        }

        /// <summary>
        /// Resets all skills to the initial state defined by their configs and finishes the global cooldown.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <remarks>
        /// State, cooldown and charges are restored and skill data entities are destroyed.
        /// An activating or active skill is interrupted: it raises only the <c>SkillInterrupted</c> event and signal and no <c>Deactivate</c> actions run.
        /// Skills with <see cref="SkillConfig.AutoActivate"/> are not activated again.
        /// </remarks>
        internal void ResetAllSkills(Frame frame)
        {
            if (IsInitialized == false)
                return;

            LockDepth += 1;

            try
            {
                GlobalCooldown = default;

                QListPtr<Skill> active = Active;

                QList<Skill> skills = frame.ResolveList(active);
                for (int i = 0; i < skills.Count; ++i)
                {
                    Skill* skill = skills.GetPointer(i);
                    if (skill->IsDestroyed)
                        continue;

                    SkillRef skillRef      = skill->Reference;
                    AssetRef skillConfig   = skill->Config;
                    bool     isInterrupted = skill->State == ESkillState.Activating || skill->State == ESkillState.Active;

                    skill->Reset(frame, Entity);

                    if (isInterrupted)
                    {
                        SkillConfig config = frame.FindAsset<SkillConfig>(skillConfig);

                        frame.Events.SkillInterrupted(skillRef, config, SkillResult.Interrupted);
                        frame.Signals.SkillInterrupted(skillRef, SkillResult.Interrupted);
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
        /// Initializes the component and creates the skills defined by the prototype. Called by the <see cref="SkillSystem"/> when the component is added.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity the component was added to.</param>
        /// <exception cref="System.InvalidOperationException">The component is already initialized.</exception>
        internal void Initialize(Frame frame, EntityRef entity)
        {
            if (IsInitialized)
                throw new System.InvalidOperationException($"{nameof(Skills)} component is already initialized!");

            int skillCount = 2;

            if (frame.TryResolveList(Pending, out QList<SkillCreateInfo> pendingSkills))
            {
                skillCount = System.Math.Max(skillCount, pendingSkills.Count);
            }

            Entity = entity;
            Active = frame.AllocateList<Skill>(skillCount);

            ApplyDeferredChanges(frame);
        }

        /// <summary>
        /// Removes all skills and frees the lists. Called by the <see cref="SkillSystem"/> when the component is removed.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void Deinitialize(Frame frame)
        {
            if (frame.TryResolveList(Active, out QList<Skill> skills))
            {
                if (IsInitialized)
                {
                    LockDepth += 1;

                    try
                    {
                        for (int i = skills.Count - 1; i >= 0; --i)
                        {
                            Skill* skill = skills.GetPointer(i);
                            if (skill->IsDestroyed == false)
                            {
                                RemoveSkill(frame, skill);
                            }
                        }
                    }
                    finally
                    {
                        LockDepth -= 1;
                    }

                    skills = frame.ResolveList(Active);
                }

                for (int i = 0; i < skills.Count; ++i)
                {
                    Skill* skill = skills.GetPointer(i);
                    if (skill->DataEntity.IsValid)
                    {
                        frame.Destroy(skill->DataEntity);
                        skill->DataEntity = default;
                    }
                }
            }

            frame.TryFreeList(Active);
            frame.TryFreeList(Pending);

            Active  = default;
            Pending = default;
            Entity  = default;
        }

        /// <summary>
        /// Advances the global cooldown and updates all skills. Called by the <see cref="SkillSystem"/> every frame.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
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
                GlobalCooldown = FPMath.Max(0, GlobalCooldown - frame.DeltaTime);

                QListPtr<Skill> active = Active;

                QList<Skill> skills = frame.ResolveList(active);
                for (int i = 0; i < skills.Count; ++i)
                {
                    Skill* skill = skills.GetPointer(i);
                    skill->Update(frame, Entity);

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
                    Log.Error($"[{frame.Number}] {Entity} finished {nameof(Skills)}.{nameof(Update)}() with {nameof(LockDepth)} = {LockDepth} - there's a leak while modifying skills. Resetting to 0.");
                    LockDepth = 0;
                }
            }
        }

        private SkillRef CreateSkill(Frame frame, AssetRef skillConfig, bool activate, int index, bool deferIfLocked)
        {
            if (IsInitialized == false)
                return SkillRef.None;

            SkillConfig config = frame.FindAsset<SkillConfig>(skillConfig);
            if (config == null)
                throw new System.ArgumentException($"Skill config {skillConfig} not found!");

            return CreateSkill(frame, config, activate, index, deferIfLocked);
        }

        private SkillRef CreateSkill(Frame frame, SkillConfig skillConfig, bool activate, int index, bool deferIfLocked)
        {
            if (skillConfig == null)
                throw new System.ArgumentNullException(nameof(skillConfig));

            LastSkillId += 1;

            SkillRef skillRef = new SkillRef(Entity, LastSkillId);

            if (deferIfLocked && IsLocked)
            {
                if (frame.TryResolveList(Pending, out QList<SkillCreateInfo> pendingSkills) == false)
                {
                    pendingSkills = frame.AllocateList<SkillCreateInfo>(2);
                    Pending = pendingSkills;
                }

                SkillCreateInfo pendingSkill = default;
                pendingSkill.Reference = skillRef;
                pendingSkill.Config    = skillConfig;
                pendingSkill.Activate  = activate;
                pendingSkill.Index     = index;
                pendingSkill.HasIndex  = index >= 0;

                pendingSkills.Add(pendingSkill);

                return pendingSkill.Reference;
            }

            Skill skill = new Skill(skillRef, skillConfig);

            QList<Skill> skills        = frame.ResolveList(Active);
            int          insertedIndex = InsertSkill(skills, skill, index);

            if (activate || skill.AutoActivate)
            {
                ActivateSkill(frame, insertedIndex);
            }

            SkillAdded(frame, skill.Reference, skillConfig);

            return skill.Reference;
        }

        private SkillRef CreateSkill(Frame frame, in SkillCreateInfo createInfo)
        {
            SkillConfig config = frame.FindAsset<SkillConfig>(createInfo.Config);
            if (config == null)
                throw new System.ArgumentException($"Skill config {createInfo.Config} not found!");

            SkillRef skillRef = createInfo.Reference;
            if (skillRef.IsValid == false)
            {
                LastSkillId += 1;
                skillRef = new SkillRef(Entity, LastSkillId);
            }

            Skill skill = new Skill(skillRef, config);

            QList<Skill> skills        = frame.ResolveList(Active);
            int          insertedIndex = InsertSkill(skills, skill, createInfo.HasIndex ? createInfo.Index : -1);

            if (createInfo.Activate || skill.AutoActivate)
            {
                ActivateSkill(frame, insertedIndex);
            }

            SkillAdded(frame, skill.Reference, config);

            return skill.Reference;
        }

        private static int InsertSkill(QList<Skill> skills, Skill skill, int index)
        {
            if (index < 0 || index >= skills.Count)
            {
                skills.Add(skill);
                return skills.Count - 1;
            }

            skills.Add(skill);

            for (int i = skills.Count - 1; i > index; --i)
            {
                skills[i] = skills[i - 1];
            }

            skills[index] = skill;
            return index;
        }

        private SkillRef ReplaceSkill(Frame frame, Skill* skill, AssetRef skillConfig, bool activate)
        {
            if (skill->IsDestroyed || skill->State != ESkillState.None)
                return SkillRef.None;

            SkillConfig config = frame.FindAsset<SkillConfig>(skillConfig);
            if (config == null)
                throw new System.ArgumentException($"Skill config {skillConfig} not found!");

            LockDepth += 1;

            try
            {
                SkillRef skillRef = skill->Reference;

                skill->Reset(frame, Entity);

                SkillRemoved(frame, skillRef);

                LastSkillId += 1;

                SkillRef newSkillRef = new SkillRef(Entity, LastSkillId);

                *skill = new Skill(newSkillRef, config);

                if (activate || skill->AutoActivate)
                {
                    ActivateSkill(frame, skill);
                }

                SkillAdded(frame, newSkillRef, config);

                ApplyDeferredChanges(frame);

                return newSkillRef;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        private bool RemoveSkill(Frame frame, Skill* skill)
        {
            SkillRef skillRef = skill->Reference;

            LockDepth += 1;

            try
            {
                skill->Deactivate(frame, Entity);
                skill->Reset(frame, Entity);

                skill->IsDestroyed = true;

                SkillRemoved(frame, skillRef);

                ApplyDeferredChanges(frame);

                return true;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        private bool TryGetActiveSkillInGroup(Frame frame, bool isActivating, int group, out Skill* skill)
        {
            QList<Skill> skills = frame.ResolveList(Active);
            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* current = skills.GetPointer(i);
                if (IsSkillInGroupAndActive(current, group, isActivating))
                {
                    skill = current;
                    return true;
                }
            }

            skill = default;
            return false;
        }

        private SkillResult CanActivateSkill(Frame frame, Skill* skill, bool isPreviewQuery)
        {
            if (skill->IsDestroyed)
                return SkillResult.Destroyed;
            if (skill->State != ESkillState.None)
                return SkillResult.NotReady;

            if (skill->UseGroups && skill->GroupTakeover == false)
            {
                if (TryGetActiveSkillInGroup(frame, true, skill->Group, out Skill* activeSkillInGroup))
                    return SkillResult.BlockedByGroup;
            }

            return skill->CanActivate(frame, Entity, true, true, true, isPreviewQuery);
        }

        private SkillResult ActivateSkill(Frame frame, Skill* skill)
        {
            SkillRef skillRef    = skill->Reference;
            AssetRef skillConfig = skill->Config;

            if (skill->IsDestroyed)
                return RefuseActivation(frame, skillRef, skillConfig, SkillResult.Destroyed);
            if (skill->State != ESkillState.None)
                return RefuseActivation(frame, skillRef, skillConfig, SkillResult.NotReady);

            LockDepth += 1;

            try
            {
                SkillResult result = SkillResult.Success;

                if (skill->UseGroups)
                {
                    if (skill->GroupTakeover)
                    {
                        result = skill->CanActivate(frame, Entity);
                        if (result == SkillResult.Success)
                        {
                            int skillGroup = skill->Group;

                            DeactivateSkillsInGroup(frame, skillGroup, SkillResult.GroupTakeover);

                            if (TryGetSkill(frame, skillRef, out skill) == false)
                            {
                                result = SkillResult.Destroyed;
                            }
                            else if (TryGetActiveSkillInGroup(frame, true, skillGroup, out Skill* activeSkillInGroup))
                            {
                                result = SkillResult.BlockedByGroup;
                            }
                        }
                    }
                    else
                    {
                        if (TryGetActiveSkillInGroup(frame, true, skill->Group, out Skill* activeSkillInGroup))
                        {
                            result = SkillResult.BlockedByGroup;
                        }
                    }
                }

                if (result == SkillResult.Success)
                {
                    result = skill->Activate(frame, Entity);
                }
                else
                {
                    RefuseActivation(frame, skillRef, skillConfig, result);
                }

                ApplyDeferredChanges(frame);

                return result;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        private SkillResult RefuseActivation(Frame frame, SkillRef skillRef, AssetRef skillConfig, SkillResult result)
        {
            SkillConfig config = frame.FindAsset<SkillConfig>(skillConfig);

            frame.Events.SkillFailed(skillRef, config, result);
            frame.Signals.SkillFailed(skillRef, result);

            return result;
        }

        private bool DeactivateSkill(Frame frame, Skill* skill, SkillResult result)
        {
            LockDepth += 1;

            try
            {
                bool isDeactivated = skill->Deactivate(frame, Entity, result);

                ApplyDeferredChanges(frame);

                return isDeactivated;
            }
            finally
            {
                LockDepth -= 1;
            }
        }

        private bool DeactivateSkillsInGroup(Frame frame, int group, SkillResult result)
        {
            QList<Skill> skills     = frame.ResolveList(Active);
            SkillRef*    skillRefs  = stackalloc SkillRef[skills.Count];
            int          groupCount = 0;

            for (int i = 0, count = skills.Count; i < count; ++i)
            {
                Skill* skill = skills.GetPointer(i);

                if (IsSkillInGroupAndActive(skill, group, true))
                {
                    skillRefs[groupCount] = skill->Reference;
                    groupCount += 1;
                }
            }

            bool isDeactivated = false;

            for (int i = 0; i < groupCount; ++i)
            {
                if (TryGetSkill(frame, skillRefs[i], out Skill* skill) == false)
                    continue;
                if (IsSkillInGroupAndActive(skill, group, true) == false)
                    continue;

                isDeactivated |= DeactivateSkill(frame, skill, result);
            }

            return isDeactivated;
        }

        private static bool IsSkillInGroupAndActive(Skill* skill, int group, bool isActivating)
        {
            if (skill->IsDestroyed)
                return false;
            if (skill->State != ESkillState.Active && (isActivating == false || skill->State != ESkillState.Activating))
                return false;

            return skill->UseGroups && skill->Group == group;
        }

        private void ApplyDeferredChanges(Frame frame)
        {
            if (LockDepth > 1)
                return;

            QListPtr<Skill> active = Active;

            if (frame.TryResolveList(active, out QList<Skill> skills) == false)
                return;

            RemoveDestroyedSkills(skills);

            int passes = 0;

            while (frame.TryResolveList(Pending, out QList<SkillCreateInfo> pendingSkills))
            {
                Pending = default;

                if (passes >= MaxDeferredChangePasses)
                {
                    Log.Error($"Skills of entity {Entity} are still adding skills after {MaxDeferredChangePasses} passes, {pendingSkills.Count} pending skills dropped. Check for skill configs that add each other.");
                    frame.FreeList<SkillCreateInfo>(pendingSkills);
                    break;
                }

                passes += 1;

                try
                {
                    for (int i = 0; i < pendingSkills.Count; ++i)
                    {
                        CreateSkill(frame, pendingSkills[i]);

                        if (Active != active)
                            break;
                    }
                }
                finally
                {
                    frame.FreeList<SkillCreateInfo>(pendingSkills);
                }

                if (Active != active)
                    return;

                skills = frame.ResolveList(Active);

                RemoveDestroyedSkills(skills);
            }
        }

        private static void RemoveDestroyedSkills(QList<Skill> skills)
        {
            for (int i = skills.Count - 1; i >= 0; --i)
            {
                Skill* skill = skills.GetPointer(i);
                if (skill->IsDestroyed)
                {
                    skills.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Partial method called after a skill is added, also for the new skill when a skill is replaced.
        /// A skill that is activated when it is added is already triggered at that point.
        /// Implement it to react to the new skill.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the added skill.</param>
        /// <param name="skillConfig">Config of the added skill.</param>
        partial void SkillAdded(Frame frame, SkillRef skillRef, AssetRef skillConfig);

        /// <summary>
        /// Partial method called when a skill is removed or replaced, after the skill is deactivated and reset. Implement it to react to the removed skill.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="skillRef">Reference of the removed skill.</param>
        partial void SkillRemoved(Frame frame, SkillRef skillRef);
    }
}
