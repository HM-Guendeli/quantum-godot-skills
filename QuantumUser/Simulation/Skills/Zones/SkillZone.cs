namespace Quantum
{
    using System.Collections.Generic;
    using Photon.Deterministic;
    using Quantum.Addons.Skills;
    using Quantum.Collections;
    using Quantum.Physics2D;
    using Quantum.Physics3D;

    /// <summary>
    /// Component of a zone entity. It applies the effects of its <see cref="SkillZoneConfig"/> to the entities whose colliders enter, stay in and leave its collider. The zone checks the overlaps every <see cref="QueryInterval"/> seconds, or every frame with 0.
    /// </summary>
    public unsafe partial struct SkillZone
    {
        /// <summary>
        /// True if the zone is enabled: it detects the entities inside its collider and applies its effects.
        /// </summary>
        public bool IsEnabled { get => HasFlag(1 << 0); private set => SetFlag(1 << 0, value); }

        /// <summary>
        /// True if the zone is enabled and ticking, and executes tick effects based on <see cref="TickInterval"/>.
        /// </summary>
        public bool IsTicking => IsEnabled && TickInterval >= FP._0;

        /// <summary>
        /// Progress towards the next tick in range 0 to 1. Returns 0 if the zone is disabled, if ticking is disabled or if the zone ticks every frame.
        /// </summary>
        public FP TickProgress => IsEnabled && TickInterval > FP._0 ? FPMath.Clamp01(TickTime / TickInterval) : FP._0;

        /// <summary>
        /// True if the component is initialized, which happens when it is added to an entity.
        /// </summary>
        private bool IsInitialized => Entity.IsValid;

        /// <summary>
        /// Enables or disables the zone. Disabling applies the exit effects to all entities inside the zone and resets ticking to <see cref="SkillZoneConfig.InitialTickOffset"/>.
        /// An enabled zone detects the entities inside in its next update.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="enabled">True to enable the zone, false to disable it.</param>
        internal void SetEnabled(Frame frame, bool enabled)
        {
            if (IsInitialized == false || IsEnabled == enabled)
                return;

            IsEnabled = enabled;
            if (IsEnabled)
                return;

            ExitAllEntities(frame);
            RequestRefresh();

            SkillZoneConfig config = frame.FindAsset<SkillZoneConfig>(Config.Id);
            if (config != null)
            {
                ResetTickTime(config);
            }
        }

        /// <summary>
        /// Makes the zone detect the entities inside in its next update, regardless of <see cref="QueryInterval"/>.
        /// The following detections continue every <see cref="QueryInterval"/> seconds from that update.
        /// </summary>
        internal void RequestRefresh()
        {
            QueryTime = 0;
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
                throw new System.InvalidOperationException($"{nameof(SkillZone)} component is already initialized!");

            Entity    = entity;
            IsEnabled = true;

            SkillZoneConfig config = frame.FindAsset<SkillZoneConfig>(Config.Id);
            if (config == null)
                return;

            TickInterval = config.TickInterval;

            ResetTickTime(config);
        }

        /// <summary>
        /// Applies the exit effects to all entities inside the zone, frees the entity list and deinitializes the component.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void Deinitialize(Frame frame)
        {
            if (IsInitialized == false)
                return;

            IsEnabled = false;

            ExitAllEntities(frame);

            frame.TryFreeList(Entities);

            Entities = default;
            Entity   = default;
        }

        /// <summary>
        /// Every <see cref="QueryInterval"/> seconds, finds the entities overlapping the zone's collider and applies the exit and enter effects to the entities that left or entered the zone.
        /// Then advances ticking and applies the tick effects to all entities inside the zone.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void Update(Frame frame)
        {
            if (IsInitialized == false || IsEnabled == false)
                return;

            if (QueryTime > 0)
            {
                QueryTime -= frame.DeltaTime;
            }

            if (QueryTime <= 0)
            {
                QueryTime += FPMath.Max(QueryInterval, FP._0);

                UpdateEntities(frame);

                if (IsEnabled == false)
                    return;
                if (frame.Exists(Entity) == false)
                    return;
            }

            if (TickInterval == 0)
            {
                Tick(frame);
            }
            else if (TickInterval > 0)
            {
                TickTime = FPMath.Min(TickTime, TickInterval) + frame.DeltaTime;

                while (IsEnabled && TickInterval > 0 && TickTime >= TickInterval)
                {
                    TickTime -= TickInterval;

                    if (Tick(frame) == false)
                        return;
                }
            }
        }

        private void ResetTickTime(SkillZoneConfig config)
        {
            TickTime = TickInterval * (FP._1 - FPMath.Clamp01(config.InitialTickOffset));
        }

        private void ExitAllEntities(Frame frame)
        {
            if (frame.TryResolveList(Entities, out QList<EntityRef> entities) == false)
                return;

            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                for (int i = 0, count = entities.Count; i < count; ++i)
                {
                    EntityRef entity = entities[i];
                    if (frame.Exists(entity))
                    {
                        targets.Add(entity);
                    }
                }

                entities.Clear();

                SkillZoneConfig config = frame.FindAsset<SkillZoneConfig>(Config.Id);
                if (config != null)
                {
                    ProcessEffects(frame, Entity, config.OnExitEffects, targets);
                }
            }
            finally
            {
                TargetListPool.Return(targets);
            }
        }

        private void UpdateEntities(Frame frame)
        {
            List<TargetRef> overlapping = TargetListPool.Get();
            List<TargetRef> entered     = TargetListPool.Get();
            List<TargetRef> exited      = TargetListPool.Get();

            try
            {
                FindOverlappingEntities(frame, overlapping);

                bool hasEntities = frame.TryResolveList(Entities, out QList<EntityRef> entities);

                if (hasEntities)
                {
                    for (int i = entities.Count - 1; i >= 0; --i)
                    {
                        EntityRef entity = entities[i];
                        if (overlapping.Contains(entity))
                            continue;

                        entities.RemoveAt(i);

                        if (frame.Exists(entity))
                        {
                            exited.Add(entity);
                        }
                    }
                }

                if (overlapping.Count > 0)
                {
                    if (hasEntities == false)
                    {
                        entities = frame.AllocateList<EntityRef>();
                        Entities = entities;
                    }

                    for (int i = 0, count = overlapping.Count; i < count; ++i)
                    {
                        EntityRef entity = overlapping[i];

                        if (IndexOf(entities, entity) < 0)
                        {
                            entities.Add(entity);
                            entered.Add(entity);
                        }
                    }
                }

                if (exited.Count > 0 || entered.Count > 0)
                {
                    SkillZoneConfig config = frame.FindAsset<SkillZoneConfig>(Config.Id);
                    if (config != null)
                    {
                        ProcessEffects(frame, Entity, config.OnExitEffects, exited);
                        ProcessEffects(frame, Entity, config.OnEnterEffects, entered);
                    }
                }
            }
            finally
            {
                TargetListPool.Return(overlapping);
                TargetListPool.Return(entered);
                TargetListPool.Return(exited);
            }
        }

        private void FindOverlappingEntities(Frame frame, List<TargetRef> overlapping)
        {
            if (frame.Unsafe.TryGetPointer(Entity, out PhysicsCollider3D* collider3D) && collider3D->Enabled && frame.Unsafe.TryGetPointer(Entity, out Transform3D* transform3D))
            {
                HitCollection3D hits = frame.Physics3D.OverlapShape(*transform3D, collider3D->Shape, LayerMask, QueryOptions);

                for (int i = 0, count = hits.Count; i < count; ++i)
                {
                    AddOverlappingEntity(hits[i].Entity, overlapping);
                }
            }

            if (frame.Unsafe.TryGetPointer(Entity, out PhysicsCollider2D* collider2D) && collider2D->Enabled && frame.Unsafe.TryGetPointer(Entity, out Transform2D* transform2D))
            {
                HitCollection hits = frame.Physics2D.OverlapShape(*transform2D, collider2D->Shape, LayerMask, QueryOptions);

                for (int i = 0, count = hits.Count; i < count; ++i)
                {
                    AddOverlappingEntity(hits[i].Entity, overlapping);
                }
            }
        }

        private void AddOverlappingEntity(EntityRef entity, List<TargetRef> overlapping)
        {
            if (entity.IsValid && entity != Entity && overlapping.Contains(entity) == false)
            {
                overlapping.Add(entity);
            }
        }

        private bool Tick(Frame frame)
        {
            if (frame.TryResolveList(Entities, out QList<EntityRef> entities) == false)
                return true;

            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                for (int i = entities.Count - 1; i >= 0; --i)
                {
                    if (frame.Exists(entities[i]) == false)
                    {
                        entities.RemoveAt(i);
                        continue;
                    }

                    targets.Add(entities[i]);
                }

                if (targets.Count > 0)
                {
                    SkillZoneConfig config = frame.FindAsset<SkillZoneConfig>(Config.Id);
                    if (config != null)
                    {
                        ProcessEffects(frame, Entity, config.OnTickEffects, targets);
                    }
                }
            }
            finally
            {
                TargetListPool.Return(targets);
            }

            return frame.Exists(Entity);
        }

        private static void ProcessEffects(Frame frame, EntityRef entity, SkillEffect[] effects, List<TargetRef> targets)
        {
            if (effects == null || targets.Count == 0)
                return;

            for (int i = 0, count = effects.Length; i < count; ++i)
            {
                SkillEffect effect = effects[i];
                if (effect == null)
                    continue;

                effect.Process(frame, entity, targets);
            }
        }

        private static int IndexOf(QList<EntityRef> entities, EntityRef entity)
        {
            for (int i = 0, count = entities.Count; i < count; ++i)
            {
                if (entities[i] == entity)
                    return i;
            }

            return -1;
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
