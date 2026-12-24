// Native.Allocator is obsolete since Quantum 3.1 but still needed for Quantum 3.0 support.
#pragma warning disable CS0618

namespace Quantum.Addons.Skills
{
    using Photon.Deterministic;

    public partial class SkillConfig
    {
        partial void OnLoaded(IResourceManager resourceManager, Native.Allocator allocator)
        {
            for (int i = 0, count = Conditions.Length; i < count; ++i)
            {
                SkillCondition condition = Conditions[i];
                if (condition != null)
                {
                    condition.Loaded(resourceManager, allocator);
                }
            }

            for (int i = 0, count = Actions.Length; i < count; ++i)
            {
                SkillAction action = Actions[i];
                if (action != null)
                {
                    action.Loaded(resourceManager, allocator);
                }
            }
        }
    }
}
