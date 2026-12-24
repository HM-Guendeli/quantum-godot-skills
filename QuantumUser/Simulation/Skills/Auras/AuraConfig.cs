// Native.Allocator is obsolete since Quantum 3.1 but still needed for Quantum 3.0 support.
#pragma warning disable CS0618, CS0672

namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Asset that defines an aura: its duration, stacking, ticking, effects and view objects.
    /// </summary>
    /// <remarks>
    /// Effects of an aura are applied to the entity that owns the aura, with the aura itself being a source.
    /// The class is partial and can be extended with game specific fields. Derived classes and implemented interfaces can be used to look up auras by type.
    /// </remarks>
    public unsafe partial class AuraConfig : AssetObject
    {
        /// <summary>
        /// Time in seconds the aura lasts. With 0 the aura is removed right after it is added, a negative value makes it infinite.
        /// </summary>
        [Header("Settings")]
        [InspectorTooltip]
        public FP Duration = 1;

        /// <summary>
        /// Defines how the <see cref="Duration"/> changes when the aura is applied again to an existing aura. Infinite auras are never changed.
        /// </summary>
        [InspectorTooltip("Keep - The aura keeps its `Duration` and elapsed time.\nOverride - The aura restarts with the `Duration` of the new application.\nRefresh - The aura restarts with the `Duration` of the new application, or with its remaining time if that is longer.\nExtend - The `Duration` is extended by `Duration Extension`, until the remaining time reaches `Max Duration`. The elapsed time is kept.")]
        public EAuraDurationPolicy DurationPolicy = EAuraDurationPolicy.Refresh;

        /// <summary>
        /// Time in seconds added to the current <see cref="Duration"/> if the <see cref="DurationPolicy"/> is set to <see cref="EAuraDurationPolicy.Extend"/>.
        /// </summary>
        [EnableIf(nameof(SupportsExtending)), InspectorTooltip]
        public FP DurationExtension = 1;

        /// <summary>
        /// Maximum time in seconds the aura can have left after it is extended if the <see cref="DurationPolicy"/> is set to <see cref="EAuraDurationPolicy.Extend"/>.
        /// With 0 the extension is not limited.
        /// </summary>
        [EnableIf(nameof(SupportsExtending)), InspectorTooltip]
        public FP MaxDuration = 0;

        /// <summary>
        /// Defines whether a repeated application adds a separate aura or stacks on an existing one.
        /// </summary>
        [Space]
        [InspectorTooltip("None - Every application adds a separate aura.\nInstigator - An application with the same instigator stacks on the existing aura. Different instigators add separate auras.\nAny - Every application stacks on the existing aura, which takes over the instigator of the latest application.")]
        public EAuraStackPolicy StackPolicy = EAuraStackPolicy.Instigator;

        /// <summary>
        /// Maximum number of stacks. Every application of the aura adds stacks until the maximum is reached.
        /// An application never lowers the stacks of the aura, and one with more stacks than the maximum sets the aura to its own stacks.
        /// </summary>
        [EnableIf(nameof(SupportsStacking)), InspectorTooltip]
        public byte MaxStacks = 1;

        /// <summary>
        /// Time in seconds between two ticks. With 0 the aura ticks every frame, a negative value disables ticking.
        /// </summary>
        [Space]
        [TickFields, InspectorTooltip]
        public FP TickInterval = -1;

        /// <summary>
        /// Delay of the first tick as a fraction of <see cref="TickInterval"/>. With 0 the first tick runs right after the aura is added, with 1 after a full interval.
        /// </summary>
        [TickFields, RangeEx(0.0f, 1.0f), InspectorTooltip]
        public FP InitialTickOffset = 0;

        /// <summary>
        /// Effects applied when the aura is added.
        /// </summary>
        [Space]
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnActivateEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// Effects applied when the aura is removed or expires.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnDeactivateEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// Effects applied when an application of the aura stacks on an existing aura.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnRefreshEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// Effects applied on every tick.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnTickEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// View prefabs spawned for the aura, either while the aura is active or on an aura event.
        /// </summary>
        [Space]
        [InspectorTooltip]
        public AuraViewObject[] ViewObjects = Array.Empty<AuraViewObject>();

        private bool SupportsExtending => DurationPolicy == EAuraDurationPolicy.Extend;
        private bool SupportsStacking  => StackPolicy != EAuraStackPolicy.None;

        /// <summary>
        /// Applies <see cref="OnActivateEffects"/>.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity that owns the aura.</param>
        /// <param name="aura">Pointer to the aura.</param>
        internal void Activate(Frame frame, EntityRef entity, Aura* aura)
        {
            ProcessEffects(frame, OnActivateEffects, entity, aura->Reference);
        }

        /// <summary>
        /// Applies <see cref="OnDeactivateEffects"/>.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity that owns the aura.</param>
        /// <param name="aura">Pointer to the aura.</param>
        internal void Deactivate(Frame frame, EntityRef entity, Aura* aura)
        {
            ProcessEffects(frame, OnDeactivateEffects, entity, aura->Reference);
        }

        /// <summary>
        /// Applies <see cref="OnRefreshEffects"/>.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity that owns the aura.</param>
        /// <param name="aura">Pointer to the aura.</param>
        internal void Refresh(Frame frame, EntityRef entity, Aura* aura)
        {
            ProcessEffects(frame, OnRefreshEffects, entity, aura->Reference);
        }

        /// <summary>
        /// Applies <see cref="OnTickEffects"/>.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity that owns the aura.</param>
        /// <param name="aura">Pointer to the aura.</param>
        internal void Tick(Frame frame, EntityRef entity, Aura* aura)
        {
            ProcessEffects(frame, OnTickEffects, entity, aura->Reference);
        }

        private static void ProcessEffects(Frame frame, SkillEffect[] effects, EntityRef entity, SourceRef auraAsSource)
        {
            if (effects.Length == 0)
                return;

            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                targets.Add(entity);

                for (int i = 0, count = effects.Length; i < count; ++i)
                {
                    SkillEffect effect = effects[i];
                    if (effect == null)
                        continue;

                    effect.Process(frame, auraAsSource, targets);
                }
            }
            finally
            {
                TargetListPool.Return(targets);
            }
        }

        /// <summary>
        /// Validates the effects and view objects after the asset is loaded. Implement the OnLoaded partial method to add custom logic.
        /// </summary>
        /// <param name="resourceManager">Resource manager that loaded the asset.</param>
        /// <param name="allocator">Allocator of the asset database.</param>
        public override sealed void Loaded(IResourceManager resourceManager, Native.Allocator allocator)
        {
            if (OnActivateEffects == null)
                OnActivateEffects = Array.Empty<SkillEffect>();

            if (OnDeactivateEffects == null)
                OnDeactivateEffects = Array.Empty<SkillEffect>();

            if (OnRefreshEffects == null)
                OnRefreshEffects = Array.Empty<SkillEffect>();

            if (OnTickEffects == null)
                OnTickEffects = Array.Empty<SkillEffect>();

            if (ViewObjects == null)
                ViewObjects = Array.Empty<AuraViewObject>();

            for (int i = 0, count = OnActivateEffects.Length; i < count; ++i)
            {
                if (OnActivateEffects[i] == null)
                {
                    Log.Error($"{nameof(AuraConfig)} \"{Path}\" has an invalid effect at {nameof(OnActivateEffects)}[{i}].");
                }
            }

            for (int i = 0, count = OnDeactivateEffects.Length; i < count; ++i)
            {
                if (OnDeactivateEffects[i] == null)
                {
                    Log.Error($"{nameof(AuraConfig)} \"{Path}\" has an invalid effect at {nameof(OnDeactivateEffects)}[{i}].");
                }
            }

            for (int i = 0, count = OnRefreshEffects.Length; i < count; ++i)
            {
                if (OnRefreshEffects[i] == null)
                {
                    Log.Error($"{nameof(AuraConfig)} \"{Path}\" has an invalid effect at {nameof(OnRefreshEffects)}[{i}].");
                }
            }

            for (int i = 0, count = OnTickEffects.Length; i < count; ++i)
            {
                if (OnTickEffects[i] == null)
                {
                    Log.Error($"{nameof(AuraConfig)} \"{Path}\" has an invalid effect at {nameof(OnTickEffects)}[{i}].");
                }
            }

#if QUANTUM_UNITY
            for (int i = 0, count = ViewObjects.Length; i < count; ++i)
            {
                if (ViewObjects[i] == null)
                {
                    Log.Error($"{nameof(AuraConfig)} \"{Path}\" has an invalid prefab at {nameof(ViewObjects)}[{i}].");
                }
            }
#endif

            OnLoaded(resourceManager, allocator);
        }

        /// <summary>
        /// Partial method called at the end of <see cref="Loaded"/>, after the asset is validated. Implement it to add custom logic.
        /// </summary>
        /// <param name="resourceManager">Resource manager that loaded the asset.</param>
        /// <param name="allocator">Allocator of the asset database.</param>
        partial void OnLoaded(IResourceManager resourceManager, Native.Allocator allocator);
    }
}
