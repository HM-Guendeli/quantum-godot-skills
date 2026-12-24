// Native.Allocator is obsolete since Quantum 3.1 but still needed for Quantum 3.0 support.
#pragma warning disable CS0618, CS0672

namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine;
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Asset that defines the effects of a zone. The zone entity is the source of the effects.
    /// </summary>
    public unsafe partial class SkillZoneConfig : AssetObject
    {
        /// <summary>
        /// Time in seconds between two ticks. With 0 the zone ticks every frame, a negative value disables ticking.
        /// </summary>
        [Header("Settings")]
        [TickFields, InspectorTooltip]
        public FP TickInterval = -1;

        /// <summary>
        /// Delay of the first tick as a fraction of <see cref="TickInterval"/>.
        /// With 0 the zone ticks right in its first update and affects the entities that are already inside, with 1 after a full interval.
        /// </summary>
        [TickFields, RangeEx(0.0f, 1.0f), InspectorTooltip]
        public FP InitialTickOffset = 0;

        /// <summary>
        /// Effects applied to an entity that enters the zone.
        /// </summary>
        [Space]
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnEnterEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// Effects applied to an entity that leaves the zone, and to all entities inside when the zone is removed.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnExitEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// Effects applied on every tick to all entities inside the zone.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnTickEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// Validates the effects after the asset is loaded. Implement the OnLoaded partial method to add custom logic.
        /// </summary>
        /// <param name="resourceManager">Resource manager that loaded the asset.</param>
        /// <param name="allocator">Allocator of the asset database.</param>
        public override sealed void Loaded(IResourceManager resourceManager, Native.Allocator allocator)
        {
            if (OnEnterEffects == null)
                OnEnterEffects = Array.Empty<SkillEffect>();

            if (OnExitEffects == null)
                OnExitEffects = Array.Empty<SkillEffect>();

            if (OnTickEffects == null)
                OnTickEffects = Array.Empty<SkillEffect>();

            for (int i = 0, count = OnEnterEffects.Length; i < count; ++i)
            {
                if (OnEnterEffects[i] == null)
                {
                    Log.Error($"{nameof(SkillZoneConfig)} \"{Path}\" has an invalid effect at {nameof(OnEnterEffects)}[{i}].");
                }
            }

            for (int i = 0, count = OnExitEffects.Length; i < count; ++i)
            {
                if (OnExitEffects[i] == null)
                {
                    Log.Error($"{nameof(SkillZoneConfig)} \"{Path}\" has an invalid effect at {nameof(OnExitEffects)}[{i}].");
                }
            }

            for (int i = 0, count = OnTickEffects.Length; i < count; ++i)
            {
                if (OnTickEffects[i] == null)
                {
                    Log.Error($"{nameof(SkillZoneConfig)} \"{Path}\" has an invalid effect at {nameof(OnTickEffects)}[{i}].");
                }
            }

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
