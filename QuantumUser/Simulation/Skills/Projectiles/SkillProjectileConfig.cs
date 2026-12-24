// Native.Allocator is obsolete since Quantum 3.1 but still needed for Quantum 3.0 support.
#pragma warning disable CS0618, CS0672

namespace Quantum.Addons.Skills
{
    using System;
    using UnityEngine;
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Asset that defines what happens when a projectile hits an entity or a static collider, or when its lifetime expires.
    /// </summary>
    public unsafe partial class SkillProjectileConfig : AssetObject
    {
        /// <summary>
        /// Effects applied on a hit, with the projectile entity as their source.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnHitEffects = Array.Empty<SkillEffect>();

        /// <summary>
        /// Target the <see cref="OnHitEffects"/> are applied to on a hit, searched with the projectile as the origin. If not set, the effects are applied to whatever the projectile hit.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillTarget Target;

        /// <summary>
        /// Validates the effects after the asset is loaded. Implement the OnLoaded partial method to add custom logic.
        /// </summary>
        /// <param name="resourceManager">Resource manager that loaded the asset.</param>
        /// <param name="allocator">Allocator of the asset database.</param>
        public override sealed void Loaded(IResourceManager resourceManager, Native.Allocator allocator)
        {
            if (OnHitEffects == null)
                OnHitEffects = Array.Empty<SkillEffect>();

            for (int i = 0, count = OnHitEffects.Length; i < count; ++i)
            {
                if (OnHitEffects[i] == null)
                {
                    Log.Error($"{nameof(SkillProjectileConfig)} \"{Path}\" has an invalid effect at {nameof(OnHitEffects)}[{i}].");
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
