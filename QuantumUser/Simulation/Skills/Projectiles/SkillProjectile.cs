namespace Quantum
{
    using System.Collections.Generic;
    using Photon.Deterministic;
    using Quantum.Addons.Skills;
    using Quantum.Collections;
    using Quantum.Physics2D;
    using Quantum.Physics3D;

    /// <summary>
    /// Component of a projectile entity.
    /// It applies the hit effects of its <see cref="SkillProjectileConfig"/> to what it hits and destroys the projectile when its <see cref="Lifetime"/> expires.
    /// </summary>
    /// <remarks>
    /// The component handles hits only, the movement of the projectile is up to the game.
    /// The projectile detects hits with a sphere of <see cref="Radius"/> centered on the projectile, a circle on a 2D entity, or with a raycast if the radius is 0. It needs no collider.
    /// Every <see cref="QueryInterval"/> seconds, or every update with 0, the projectile checks the whole path it moved since the previous detection for hits, filtered by <see cref="LayerMask"/> and <see cref="QueryOptions"/>.
    /// A longer interval costs less and nothing on the path is skipped, but the hits come later and a target that crosses the path between two detections can be missed.
    /// The projectile also detects hits in the update in which its lifetime expires.
    /// A target is hit when the projectile starts touching it, a target still touched since the previous update is not hit again.
    /// If you want to detect hits yourself, set <see cref="DetectHits"/> to false and call <see cref="ProcessHits"/> instead.
    /// To identify the owner of the projectile, link the projectile to the source that created it with <see cref="SourceRef.LinkTo(Frame, EntityRef)"/>.
    /// The owner of the projectile is the owner of that source: for a skill or an aura the entity that has it, for an entity the owner stored in its <see cref="SourceLink"/>, or the entity itself if it has no owner.
    /// The projectile can then skip its owner, see <see cref="HitOwner"/> and <see cref="AffectOwner"/>, and the hit effects know their instigator.
    /// </remarks>
    public unsafe partial struct SkillProjectile
    {
        /// <summary>
        /// Every target is hit only once, repeated contacts with the same target are ignored.
        /// </summary>
        public bool HitOnce { get => HasFlag(1 << 0); internal set => SetFlag(1 << 0, value); }

        /// <summary>
        /// The projectile also hits the sources in its ownership chain, for example the entity that fired it.
        /// </summary>
        public bool HitOwner { get => HasFlag(1 << 1); internal set => SetFlag(1 << 1, value); }

        /// <summary>
        /// The projectile reacts to static colliders.
        /// </summary>
        public bool HitStatics { get => HasFlag(1 << 2); internal set => SetFlag(1 << 2, value); }

        /// <summary>
        /// The projectile reacts to entities.
        /// </summary>
        public bool HitDynamics { get => HasFlag(1 << 3); internal set => SetFlag(1 << 3, value); }

        /// <summary>
        /// The hit effects are applied when the lifetime of the projectile expires.
        /// Their target is the position of the projectile, unless the config has a <see cref="SkillProjectileConfig.Target"/> set.
        /// </summary>
        public bool HitOnExpire { get => HasFlag(1 << 4); internal set => SetFlag(1 << 4, value); }

        /// <summary>
        /// The projectile is destroyed when it hits a static collider. Requires <see cref="HitStatics"/>.
        /// </summary>
        public bool DestroyOnStaticHit { get => HasFlag(1 << 5); internal set => SetFlag(1 << 5, value); }

        /// <summary>
        /// The projectile is destroyed when it hits an entity. Requires <see cref="HitDynamics"/>.
        /// </summary>
        public bool DestroyOnDynamicHit { get => HasFlag(1 << 6); internal set => SetFlag(1 << 6, value); }

        /// <summary>
        /// Every target is affected by the hit effects only once during the life of the projectile.
        /// </summary>
        public bool AffectOnce { get => HasFlag(1 << 7); internal set => SetFlag(1 << 7, value); }

        /// <summary>
        /// The hit effects also affect the sources in the ownership chain of the projectile.
        /// </summary>
        public bool AffectOwner { get => HasFlag(1 << 8); internal set => SetFlag(1 << 8, value); }

        /// <summary>
        /// True if the projectile is destroyed, or is being destroyed by its current hit or its expiry, and no longer reacts to hits.
        /// </summary>
        public bool IsDestroyed { get => HasFlag(1 << 9); internal set => SetFlag(1 << 9, value); }

        /// <summary>
        /// The projectile runs its own hit detection. True by default.
        /// Set it to false to detect hits in your own code and pass them to <see cref="ProcessHits"/>.
        /// When it is set back to true, detection starts from the current position, the path moved in between is not checked
        /// and every target touched at that moment is hit as a new contact.
        /// </summary>
        public bool DetectHits { get => !HasFlag(1 << 10); internal set => SetFlag(1 << 10, !value); }

        /// <summary>
        /// True if <see cref="LastPosition"/> holds the position from the previous sweep.
        /// </summary>
        private bool HasLastPosition { get => HasFlag(1 << 11); set => SetFlag(1 << 11, value); }

        /// <summary>
        /// True if the component is initialized, which happens when it is added to an entity.
        /// </summary>
        private bool IsInitialized => Entity.IsValid;

        /// <summary>
        /// Processes hits detected outside of the projectile, for example by your own physics queries.
        /// Every target is hit in the order of the list, following the same rules as the hits found by the internal hit detection.
        /// Processing stops when a hit destroys the projectile or removes this component.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="targets">Targets the projectile hit: entities, static colliders or positions.</param>
        internal void ProcessHits(Frame frame, List<TargetRef> targets)
        {
            if (IsInitialized == false || IsDestroyed)
                return;

            EntityRef entity = Entity;

            for (int i = 0, count = targets.Count; i < count; ++i)
            {
                ProcessHit(frame, targets[i], TargetRef.None);

                if (IsAlive(frame, entity) == false)
                    return;
            }
        }

        /// <summary>
        /// Initializes the component.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity the component was added to.</param>
        /// <exception cref="System.InvalidOperationException">The component is already initialized.</exception>
        internal void Initialize(Frame frame, EntityRef entity)
        {
            if (IsInitialized)
                throw new System.InvalidOperationException($"{nameof(SkillProjectile)} component is already initialized!");

            Entity = entity;
        }

        /// <summary>
        /// Frees the lists and deinitializes the component.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void Deinitialize(Frame frame)
        {
            frame.TryFreeList(Contacts);
            frame.TryFreeList(HitTargets);
            frame.TryFreeList(AffectedTargets);

            Contacts        = default;
            HitTargets      = default;
            AffectedTargets = default;
            Entity          = default;
        }

        /// <summary>
        /// Advances the lifetime, then every <see cref="QueryInterval"/> seconds and when the lifetime expires, detects and processes the hits if <see cref="DetectHits"/> is set.
        /// Finally destroys the projectile when its lifetime expired.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void Update(Frame frame)
        {
            if (IsInitialized == false || IsDestroyed)
                return;

            EntityRef entity = Entity;

            ElapsedTime += frame.DeltaTime;

            if (DetectHits)
            {
                if (QueryTime > 0)
                {
                    QueryTime -= frame.DeltaTime;
                }

                if (QueryTime <= 0 || (Lifetime > 0 && ElapsedTime >= Lifetime))
                {
                    if (QueryTime <= 0)
                    {
                        QueryTime += FPMath.Max(QueryInterval, FP._0);
                    }

                    Sweep(frame);

                    if (IsAlive(frame, entity) == false)
                        return;
                }
            }
            else
            {
                QueryTime       = 0;
                HasLastPosition = false;

                frame.TryFreeList(Contacts);
                Contacts = default;
            }

            if (Lifetime > 0 && ElapsedTime >= Lifetime)
            {
                IsDestroyed = true;

                if (HitOnExpire)
                {
                    SkillProjectileConfig config = frame.FindAsset<SkillProjectileConfig>(Config);
                    if (config != null)
                    {
                        ApplyHitEffects(frame, config, GetPosition(frame));
                    }
                }

                if (frame.Exists(entity))
                {
                    frame.Destroy(entity);
                }
            }
        }

        private void Sweep(Frame frame)
        {
            List<TargetRef> touching      = TargetListPool.Get();
            List<TargetRef> points        = TargetListPool.Get();
            List<TargetRef> entered       = TargetListPool.Get();
            List<TargetRef> enteredPoints = TargetListPool.Get();

            try
            {
                FindTouchingTargets(frame, touching, points);

                bool hasContacts = frame.TryResolveList(Contacts, out QList<TargetRef> contacts);

                for (int i = 0, count = touching.Count; i < count; ++i)
                {
                    if (hasContacts && contacts.Contains(touching[i]))
                        continue;

                    entered.Add(touching[i]);
                    enteredPoints.Add(points[i]);
                }

                if (hasContacts)
                {
                    contacts.Clear();
                }

                if (touching.Count > 0)
                {
                    if (hasContacts == false)
                    {
                        contacts = frame.AllocateList<TargetRef>();
                        Contacts = contacts;
                    }

                    for (int i = 0, count = touching.Count; i < count; ++i)
                    {
                        contacts.Add(touching[i]);
                    }
                }

                EntityRef entity = Entity;

                for (int i = 0, count = entered.Count; i < count; ++i)
                {
                    ProcessHit(frame, entered[i], enteredPoints[i]);

                    if (IsAlive(frame, entity) == false)
                        return;
                }
            }
            finally
            {
                TargetListPool.Return(touching);
                TargetListPool.Return(points);
                TargetListPool.Return(entered);
                TargetListPool.Return(enteredPoints);
            }
        }

        private void FindTouchingTargets(Frame frame, List<TargetRef> touching, List<TargetRef> points)
        {
            bool hasTransform = false;

            if (frame.Unsafe.TryGetPointer(Entity, out Transform3D* transform3D))
            {
                hasTransform = true;

                FPVector3 position    = transform3D->Position;
                FPVector3 start       = HasLastPosition ? LastPosition : position;
                FPVector3 translation = position - start;

                LastPosition    = position;
                HasLastPosition = true;

                HitCollection3D hits = default;

                if (Radius == FP._0)
                {
                    if (translation != FPVector3.Zero)
                    {
                        hits = frame.Physics3D.LinecastAll(start, position, LayerMask, QueryOptions | QueryOptions.ComputeDetailedInfo);
                        hits.Sort(start);
                    }
                }
                else if (translation == FPVector3.Zero)
                {
                    hits = frame.Physics3D.OverlapShape(position, transform3D->Rotation, Shape3D.CreateSphere(Radius), LayerMask, QueryOptions | QueryOptions.ComputeDetailedInfo);
                    hits.Sort(position);
                }
                else
                {
                    hits = frame.Physics3D.ShapeCastAll(start, transform3D->Rotation, Shape3D.CreateSphere(Radius), translation, LayerMask, QueryOptions | QueryOptions.ComputeDetailedInfo | QueryOptions.DetectOverlapsAtCastOrigin);
                    hits.SortCastDistance();
                }

                for (int i = 0, count = hits.Count; i < count; ++i)
                {
                    Hit3D hit = hits[i];

                    if (hit.IsStatic)
                    {
                        if (hit.TryGetStaticData(frame, out StaticColliderData staticColliderData))
                        {
                            AddTouchingTarget(TargetRef.StaticCollider(frame, staticColliderData), hit.Point, touching, points);
                        }
                    }
                    else
                    {
                        AddTouchingTarget(hit.Entity, hit.Point, touching, points);
                    }
                }
            }

            if (frame.Unsafe.TryGetPointer(Entity, out Transform2D* transform2D))
            {
                hasTransform = true;

                FPVector2 position    = transform2D->Position;
                FPVector2 start       = HasLastPosition ? LastPosition.XY : position;
                FPVector2 translation = position - start;

                LastPosition    = position.XYO;
                HasLastPosition = true;

                HitCollection hits = default;

                if (Radius == FP._0)
                {
                    if (translation != FPVector2.Zero)
                    {
                        hits = frame.Physics2D.LinecastAll(start, position, LayerMask, QueryOptions | QueryOptions.ComputeDetailedInfo);
                        hits.Sort(start);
                    }
                }
                else if (translation == FPVector2.Zero)
                {
                    hits = frame.Physics2D.OverlapShape(*transform2D, Shape2D.CreateCircle(Radius), LayerMask, QueryOptions | QueryOptions.ComputeDetailedInfo);
                    hits.Sort(position);
                }
                else
                {
                    hits = frame.Physics2D.ShapeCastAll(start, transform2D->Rotation, Shape2D.CreateCircle(Radius), translation, LayerMask, QueryOptions | QueryOptions.ComputeDetailedInfo | QueryOptions.DetectOverlapsAtCastOrigin);
                    hits.SortCastDistance();
                }

                for (int i = 0, count = hits.Count; i < count; ++i)
                {
                    Hit hit = hits[i];

                    if (hit.IsStatic)
                    {
                        if (hit.TryGetStaticData(frame, out StaticColliderData staticColliderData))
                        {
                            AddTouchingTarget(TargetRef.StaticCollider(frame, staticColliderData), hit.Point, touching, points);
                        }
                    }
                    else
                    {
                        AddTouchingTarget(hit.Entity, hit.Point, touching, points);
                    }
                }
            }

            if (hasTransform == false)
            {
                HasLastPosition = false;
            }
        }

        private void AddTouchingTarget(TargetRef target, TargetRef point, List<TargetRef> touching, List<TargetRef> points)
        {
            if (target.IsValid == false)
                return;
            if (target.IsEntity && target.Entity == Entity)
                return;
            if (touching.Contains(target))
                return;

            touching.Add(target);
            points.Add(point);
        }

        private void ProcessHit(Frame frame, TargetRef target, TargetRef contactPoint)
        {
            if (target.IsValid == false)
                return;

            bool isStatic = target.IsStaticCollider;

            if (isStatic && HitStatics == false)
                return;
            if (isStatic == false && HitDynamics == false)
                return;

            EntityRef entity             = Entity;
            SourceRef projectileAsSource = entity;

            if (HitOwner == false && projectileAsSource.IsOwnedBy(frame, target))
                return;

            if (frame.TryResolveList(HitTargets, out QList<TargetRef> hitTargets) == false)
            {
                hitTargets = frame.AllocateList<TargetRef>();
                HitTargets = hitTargets;
            }

            if (hitTargets.Contains(target) == false)
            {
                hitTargets.Add(target);
            }
            else
            {
                if (HitOnce)
                    return;
            }

            LastContactPoint = contactPoint;

            SkillProjectileConfig config = frame.FindAsset<SkillProjectileConfig>(Config);
            if (config == null)
                return;

            bool destroyProjectile = isStatic ? DestroyOnStaticHit : DestroyOnDynamicHit;
            if (destroyProjectile)
            {
                IsDestroyed = true;
            }

            ApplyHitEffects(frame, config, target);

            if (destroyProjectile && frame.Exists(entity))
            {
                frame.Destroy(entity);
            }
        }

        private void ApplyHitEffects(Frame frame, SkillProjectileConfig config, TargetRef hitTarget)
        {
            EntityRef entity             = Entity;
            SourceRef projectileAsSource = entity;

            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                if (config.Target != null)
                {
                    config.Target.FindTargets(frame, entity, targets);
                }
                else
                {
                    targets.Add(hitTarget);
                }

                QList<TargetRef> affectedTargets = default;

                if (targets.Count > 0 && frame.TryResolveList(AffectedTargets, out affectedTargets) == false)
                {
                    affectedTargets = frame.AllocateList<TargetRef>();
                    AffectedTargets = affectedTargets;
                }

                for (int i = targets.Count - 1; i >= 0; --i)
                {
                    TargetRef target = targets[i];
                    if (target.IsValid == false)
                        continue;

                    if (AffectOwner == false && projectileAsSource.IsOwnedBy(frame, target))
                    {
                        targets.RemoveAt(i);
                        continue;
                    }

                    if (affectedTargets.Contains(target) == false)
                    {
                        affectedTargets.Add(target);
                    }
                    else
                    {
                        if (AffectOnce)
                        {
                            targets.RemoveAt(i);
                        }
                    }
                }

                for (int i = 0, count = config.OnHitEffects.Length; i < count; ++i)
                {
                    SkillEffect effect = config.OnHitEffects[i];
                    if (effect == null)
                        continue;

                    effect.Process(frame, projectileAsSource, targets);
                }
            }
            finally
            {
                TargetListPool.Return(targets);
            }
        }

        private static bool IsAlive(Frame frame, EntityRef entity)
        {
            return frame.Unsafe.TryGetPointer(entity, out SkillProjectile* projectile) && projectile->IsDestroyed == false;
        }

        private TargetRef GetPosition(Frame frame)
        {
            if (frame.Unsafe.TryGetPointer(Entity, out Transform3D* transform3D))
                return transform3D->Position;
            if (frame.Unsafe.TryGetPointer(Entity, out Transform2D* transform2D))
                return transform2D->Position;

            return TargetRef.None;
        }

        private bool HasFlag(ushort flag)
        {
            return (Flags & flag) == flag;
        }

        private void SetFlag(ushort flag, bool value)
        {
            if (value)
            {
                Flags |= flag;
            }
            else
            {
                Flags &= (ushort)~flag;
            }
        }
    }
}
