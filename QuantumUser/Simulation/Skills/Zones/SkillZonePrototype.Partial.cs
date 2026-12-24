namespace Quantum.Prototypes
{
    using Photon.Deterministic;
    using Quantum.Addons.Skills;

    /// <summary>
    /// Prototype of the <see cref="SkillZone"/> component.
    /// </summary>
    public unsafe partial class SkillZonePrototype
    {
        /// <summary>
        /// Config asset with the enter, exit and tick effects of the zone.
        /// </summary>
        [InspectorTooltip]
        public AssetRef<SkillZoneConfig> Config;

        /// <summary>
        /// Physics layers of the entities the zone detects.
        /// </summary>
        [InspectorTooltip]
        public LayerMask LayerMask = -1;

        /// <summary>
        /// Physics query options that select the collider types the zone detects. Only entities are detected, static colliders are ignored.
        /// </summary>
        [InspectorTooltip]
        public QueryOptions QueryOptions = QueryOptions.HitKinematics | QueryOptions.HitDynamics;

        /// <summary>
        /// Seconds between two overlap checks of the zone's collider, 0 checks every update.
        /// A longer interval costs less, but entities are detected later and an entity that passes through the zone between two checks is missed.
        /// </summary>
        [InspectorTooltip]
        public FP QueryInterval;

        partial void MaterializeUser(Frame frame, ref Quantum.SkillZone result, in PrototypeMaterializationContext context)
        {
            result.Config        = Config;
            result.LayerMask     = LayerMask;
            result.QueryOptions  = QueryOptions;
            result.QueryInterval = QueryInterval;
        }
    }
}
