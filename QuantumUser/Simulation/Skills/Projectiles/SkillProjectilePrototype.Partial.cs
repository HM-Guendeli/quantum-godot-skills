namespace Quantum.Prototypes
{
    using Photon.Deterministic;
    using Quantum.Addons.Skills;

    /// <summary>
    /// Prototype of the <see cref="SkillProjectile"/> component.
    /// </summary>
    public unsafe partial class SkillProjectilePrototype
    {
        /// <summary>
        /// Config asset with the hit effects of the projectile and the target they are applied to.
        /// </summary>
        [InspectorTooltip]
        public AssetRef<SkillProjectileConfig> Config;

        /// <summary>
        /// Radius of the projectile in meters, used to detect hits. With 0 the projectile uses a raycast.
        /// </summary>
        [InspectorTooltip]
        public FP Radius = FP._0_50;

        /// <summary>
        /// Physics layers the projectile detects hits on.
        /// </summary>
        [InspectorTooltip]
        public LayerMask LayerMask = -1;

        /// <summary>
        /// Physics query options that select the collider types the projectile detects hits on. The projectile itself is always ignored.
        /// </summary>
        [InspectorTooltip]
        public QueryOptions QueryOptions = QueryOptions.HitStatics | QueryOptions.HitKinematics | QueryOptions.HitDynamics;

        /// <summary>
        /// Seconds between two hit detections, 0 detects hits every update.
        /// A longer interval costs less and nothing on the path is skipped, but the hits come later and a target that crosses the path between two detections can be missed.
        /// </summary>
        [InspectorTooltip]
        public FP QueryInterval;

        /// <summary>
        /// Seconds until the projectile is destroyed, 0 for no limit.
        /// </summary>
        [InspectorTooltip]
        public FP Lifetime;

        /// <summary>
        /// Every target is hit only once, repeated contacts with the same target are ignored.
        /// </summary>
        [InspectorTooltip]
        public bool HitOnce;

        /// <summary>
        /// The projectile also hits the sources in its ownership chain, for example the entity that fired it.
        /// </summary>
        [InspectorTooltip]
        public bool HitOwner;

        /// <summary>
        /// The projectile reacts to static colliders.
        /// </summary>
        [InspectorTooltip]
        public bool HitStatics;

        /// <summary>
        /// The projectile reacts to entities.
        /// </summary>
        [InspectorTooltip]
        public bool HitDynamics;

        /// <summary>
        /// The hit effects are applied when the lifetime of the projectile expires.
        /// Their target is the position of the projectile, unless the config has a <see cref="SkillProjectileConfig.Target"/> set.
        /// </summary>
        [InspectorTooltip]
        public bool HitOnExpire;

        /// <summary>
        /// The projectile is destroyed when it hits a static collider. Requires <see cref="HitStatics"/>.
        /// </summary>
        [InspectorTooltip]
        public bool DestroyOnStaticHit;

        /// <summary>
        /// The projectile is destroyed when it hits an entity. Requires <see cref="HitDynamics"/>.
        /// </summary>
        [InspectorTooltip]
        public bool DestroyOnDynamicHit;

        /// <summary>
        /// Every target is affected by the hit effects only once during the life of the projectile.
        /// </summary>
        [InspectorTooltip]
        public bool AffectOnce;

        /// <summary>
        /// The hit effects also affect the sources in the ownership chain of the projectile.
        /// </summary>
        [InspectorTooltip]
        public bool AffectOwner;

        partial void MaterializeUser(Frame frame, ref Quantum.SkillProjectile result, in PrototypeMaterializationContext context)
        {
            result.Config              = Config;
            result.Radius              = Radius;
            result.LayerMask           = LayerMask;
            result.QueryOptions        = QueryOptions;
            result.QueryInterval       = QueryInterval;
            result.Lifetime            = Lifetime;
            result.HitOnce             = HitOnce;
            result.HitOwner            = HitOwner;
            result.HitStatics          = HitStatics;
            result.HitDynamics         = HitDynamics;
            result.HitOnExpire         = HitOnExpire;
            result.DestroyOnStaticHit  = DestroyOnStaticHit;
            result.DestroyOnDynamicHit = DestroyOnDynamicHit;
            result.AffectOnce          = AffectOnce;
            result.AffectOwner         = AffectOwner;
        }
    }
}
