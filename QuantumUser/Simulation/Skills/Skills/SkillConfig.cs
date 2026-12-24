// Native.Allocator is obsolete since Quantum 3.1 but still needed for Quantum 3.0 support.
#pragma warning disable CS0618, CS0672

namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine;
    using Photon.Deterministic;

    /// <summary>
    /// Asset that defines a skill: its timing, charges, group, conditions, actions and view objects.
    /// </summary>
    /// <remarks>
    /// The class is partial and can be extended with game specific fields. Derived classes and implemented interfaces can be used to look up skills by type.
    /// </remarks>
    public unsafe partial class SkillConfig : AssetObject
    {
        /// <summary>
        /// Time in seconds between triggering the skill and its activation. With 0 the skill activates in the frame it is triggered.
        /// </summary>
        [Header("Settings")]
        [InspectorTooltip]
        public FP ActivationTime;

        /// <summary>
        /// Time in seconds the skill stays active. With 0 the skill deactivates in the frame it activates and no <c>Tick</c> phase runs, a negative value keeps it active until it is deactivated manually.
        /// </summary>
        [InspectorTooltip]
        public FP Duration;

        /// <summary>
        /// Time in seconds before the skill can be activated again. The cooldown starts when the skill becomes active.
        /// </summary>
        [InspectorTooltip]
        public FP Cooldown = 1;

        /// <summary>
        /// Time in seconds between two <c>Tick</c> phases while the skill is active. With 0 the skill ticks every frame, a negative value disables ticking.
        /// </summary>
        [Space]
        [TickFields, InspectorTooltip]
        public FP TickInterval = -1;

        /// <summary>
        /// Delay of the first tick as a fraction of <see cref="TickInterval"/>. With 0 the first tick runs right after activation, with 1 after a full interval.
        /// </summary>
        [TickFields, RangeEx(0.0f, 1.0f), InspectorTooltip]
        public FP InitialTickOffset = 0;

        /// <summary>
        /// Maximum number of charges. Each activation consumes one charge. With 0 the skill does not use charges.
        /// </summary>
        [ChargeFields, InspectorTooltip]
        public int MaxCharges = 0;

        /// <summary>
        /// Number of charges the skill starts with. A value above <see cref="MaxCharges"/> is kept.
        /// </summary>
        [ChargeFields, InspectorTooltip]
        public int InitialCharges = 1;

        /// <summary>
        /// Time in seconds to replenish one charge.
        /// With 0 missing charges are replenished immediately, so the skill never runs out of charges and <see cref="InitialCharges"/> below <see cref="MaxCharges"/> has no effect.
        /// </summary>
        [ChargeFields, InspectorTooltip]
        public FP RechargeTime = 1;

        /// <summary>
        /// Group of the skill. Only one skill of a group can be activating or active at a time. With 0 the skill has no group.
        /// </summary>
        [GroupFields, SkillGroup, InspectorTooltip]
        public int Group;

        /// <summary>
        /// If enabled, activating the skill deactivates all activating and active skills of its group.
        /// If disabled, the activation fails with <see cref="SkillResult.BlockedByGroup"/> while another skill of the group is activating or active.
        /// The other skills of the group are deactivated before the activation checks run again, so their <c>Deactivate</c> actions can still make the activation fail.
        /// </summary>
        [GroupFields, InspectorTooltip]
        public bool GroupTakeover;

        /// <summary>
        /// Activates the skill automatically when it is added.
        /// </summary>
        [Space]
        [InspectorTooltip]
        public bool AutoActivate;

        /// <summary>
        /// If enabled, the skill cannot be activated during the global cooldown and starts the global cooldown when it is triggered.
        /// The duration comes from <see cref="GetDefaultGlobalCooldown()"/>.
        /// </summary>
        [GlobalCooldownLabel, InspectorTooltip]
        public bool UseGlobalCooldown = true;

        /// <summary>
        /// Keeps the data entity of the skill alive until the skill is removed or reset. Otherwise the data entity is destroyed whenever the skill returns to the idle state.
        /// </summary>
        [InspectorTooltip]
        public bool HasPersistentData;

        /// <summary>
        /// Conditions the skill must pass. Each condition selects when it is checked: when the skill is triggered, when it activates, and every frame while it is activating or active.
        /// </summary>
        [Space]
        [SerializeReference, InspectorTooltip]
        public SkillCondition[] Conditions = Array.Empty<SkillCondition>();

        /// <summary>
        /// Actions executed in the <c>Trigger</c>, <c>Activate</c>, <c>Tick</c> and <c>Deactivate</c> phases of the skill.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillAction[] Actions = Array.Empty<SkillAction>();

        /// <summary>
        /// View prefabs spawned on skill events.
        /// </summary>
        [Space]
        [InspectorTooltip]
        public SkillViewObject[] ViewObjects = Array.Empty<SkillViewObject>();

        /// <summary>
        /// Checks the conditions of an activation. Called twice from simulation, before the skill is triggered and before it becomes active.
        /// It may also be called from the view, for example to show in the UI whether the skill can be activated.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <returns><see cref="SkillResult.Success"/>, or the result of the first condition that failed.</returns>
        /// <exception cref="System.InvalidOperationException">The skill is neither idle nor activating.</exception>
        internal SkillResult CanActivate(SkillContext context)
        {
            ESkillState state = context.Skill->State;
            if (state != ESkillState.None && state != ESkillState.Activating)
                throw new InvalidOperationException($"{nameof(Skill.State)} = {state} - this should never happen in {nameof(CanActivate)}().");

            return CheckConditions(context, state == ESkillState.None ? ESkillConditionPhase.OnTrigger : ESkillConditionPhase.OnActivate);
        }

        /// <summary>
        /// Checks the conditions that are required while the skill is activating or active. Called every frame in those states.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        /// <returns><see cref="SkillResult.Success"/>, or the result of the first condition that failed.</returns>
        /// <exception cref="System.InvalidOperationException">The skill is neither activating nor active.</exception>
        internal SkillResult CheckInterrupts(SkillContext context)
        {
            ESkillState state = context.Skill->State;
            if (state != ESkillState.Activating && state != ESkillState.Active)
                throw new InvalidOperationException($"{nameof(Skill.State)} = {state} - this should never happen in {nameof(CheckInterrupts)}().");

            return CheckConditions(context, state == ESkillState.Activating ? ESkillConditionPhase.WhileActivating : ESkillConditionPhase.WhileActive);
        }

        /// <summary>
        /// Runs the <c>Trigger</c> phase of all actions.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        internal void Trigger(SkillContext context)
        {
            for (int i = 0, count = Actions.Length; i < count; ++i)
            {
                SkillAction action = Actions[i];
                if(action == null)
                    continue;

                action.Trigger(context, i);
            }
        }

        /// <summary>
        /// Runs the <c>Activate</c> phase of all actions.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        internal void Activate(SkillContext context)
        {
            for (int i = 0, count = Actions.Length; i < count; ++i)
            {
                SkillAction action = Actions[i];
                if (action == null)
                    continue;

                action.Activate(context, i);
            }
        }

        /// <summary>
        /// Runs the <c>Deactivate</c> phase of all actions.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        internal void Deactivate(SkillContext context)
        {
            for (int i = 0, count = Actions.Length; i < count; ++i)
            {
                SkillAction action = Actions[i];
                if (action == null)
                    continue;

                action.Deactivate(context, i);
            }
        }

        /// <summary>
        /// Runs the <c>Tick</c> phase of all actions.
        /// </summary>
        /// <param name="context">Context of the processed skill.</param>
        internal void Tick(SkillContext context)
        {
            for (int i = 0, count = Actions.Length; i < count; ++i)
            {
                SkillAction action = Actions[i];
                if (action == null)
                    continue;

                action.Tick(context, i);
            }
        }

        /// <summary>
        /// Validates the conditions, actions and view objects after the asset is loaded. Implement the OnLoaded partial method to add custom logic.
        /// </summary>
        /// <param name="resourceManager">Resource manager that loaded the asset.</param>
        /// <param name="allocator">Allocator of the asset database.</param>
        public override sealed void Loaded(IResourceManager resourceManager, Native.Allocator allocator)
        {
            if (Conditions == null)
                Conditions = Array.Empty<SkillCondition>();

            if (Actions == null)
                Actions = Array.Empty<SkillAction>();

            if (ViewObjects == null)
                ViewObjects = Array.Empty<SkillViewObject>();

            for (int i = 0, count = Conditions.Length; i < count; ++i)
            {
                if (Conditions[i] == null)
                {
                    Log.Error($"{nameof(SkillConfig)} \"{Path}\" has an invalid condition at {nameof(Conditions)}[{i}].");
                }
            }

            for (int i = 0, count = Actions.Length; i < count; ++i)
            {
                if (Actions[i] == null)
                {
                    Log.Error($"{nameof(SkillConfig)} \"{Path}\" has an invalid action at {nameof(Actions)}[{i}].");
                }
            }

#if QUANTUM_UNITY
            for (int i = 0, count = ViewObjects.Length; i < count; ++i)
            {
                if (ViewObjects[i] == null)
                {
                    Log.Error($"{nameof(SkillConfig)} \"{Path}\" has an invalid prefab at {nameof(ViewObjects)}[{i}].");
                }
            }
#endif

            OnLoaded(resourceManager, allocator);
        }

        private SkillResult CheckConditions(SkillContext context, ESkillConditionPhase phase)
        {
            for (int i = 0, count = Conditions.Length; i < count; ++i)
            {
                SkillCondition condition = Conditions[i];
                if (condition == null)
                    continue;

                SkillResult result = condition.IsValid(context, i, phase);
                if (result != SkillResult.Success)
                    return result;
            }

            return SkillResult.Success;
        }

        /// <summary>
        /// Partial method called at the end of <see cref="Loaded"/>, after the asset is validated. Implement it to add custom logic.
        /// </summary>
        /// <param name="resourceManager">Resource manager that loaded the asset.</param>
        /// <param name="allocator">Allocator of the asset database.</param>
        partial void OnLoaded(IResourceManager resourceManager, Native.Allocator allocator);

        /// <summary>
        /// Returns the duration of the global cooldown in seconds. The default is 1 and can be changed by implementing the <c>GetDefaultGlobalCooldown</c> partial method.
        /// </summary>
        /// <returns>Duration of the global cooldown in seconds.</returns>
        public static FP GetDefaultGlobalCooldown()
        {
            FP globalCooldown = FP._1;
            GetDefaultGlobalCooldown(ref globalCooldown);
            return globalCooldown;
        }

        /// <summary>
        /// Partial method called by <see cref="GetDefaultGlobalCooldown()"/>. Implement it to change the default duration of the global cooldown.
        /// </summary>
        /// <param name="globalCooldown">Duration of the global cooldown in seconds. It is 1 when the method is called.</param>
        static partial void GetDefaultGlobalCooldown(ref FP globalCooldown);
    }
}
