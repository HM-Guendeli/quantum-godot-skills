// Native.Allocator is obsolete since Quantum 3.1 but still needed for Quantum 3.0 support.
#pragma warning disable CS0618

namespace Quantum.Addons.Skills
{
    using Photon.Deterministic;
    using Quantum;

    public partial class SkillZoneConfig
    {
        partial void OnLoaded(IResourceManager resourceManager, Native.Allocator allocator)
        {
            for (int i = 0, count = OnEnterEffects.Length; i < count; ++i)
            {
                SkillEffect effect = OnEnterEffects[i];
                if (effect != null)
                {
                    effect.Loaded(resourceManager, allocator);
                }
            }

            for (int i = 0, count = OnExitEffects.Length; i < count; ++i)
            {
                SkillEffect effect = OnExitEffects[i];
                if (effect != null)
                {
                    effect.Loaded(resourceManager, allocator);
                }
            }
        }
    }
}
