// Native.Allocator is obsolete since Quantum 3.1 but still needed for Quantum 3.0 support.
#pragma warning disable CS0618

namespace Quantum.Addons.Skills
{
    using Photon.Deterministic;
    using Quantum;

    public partial class SpawnEntityAction
    {
        internal override void Loaded(IResourceManager resourceManager, Native.Allocator allocator)
        {
            if (Locations != null)
            {
                Locations.Loaded(resourceManager, allocator);
            }
        }
    }
}
