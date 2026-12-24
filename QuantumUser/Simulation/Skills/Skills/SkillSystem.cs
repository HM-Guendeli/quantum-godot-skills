namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// System that initializes, updates and deinitializes <see cref="Skills"/>, <see cref="SkillProjectile"/> and <see cref="SkillZone"/> components and destroys entities spawned by skills.
    /// Every frame it updates the skills first, then the projectiles, then the zones. Culled entities are skipped. An exception in the update of one component is logged and does not stop the updates of the others.
    /// </summary>
    public unsafe partial class SkillSystem : SystemMainThread, ISignalOnComponentAdded<Skills>, ISignalOnComponentRemoved<Skills>, ISignalOnComponentAdded<SkillProjectile>, ISignalOnComponentRemoved<SkillProjectile>, ISignalOnComponentAdded<SkillZone>, ISignalOnComponentRemoved<SkillZone>, ISignalOnComponentRemoved<SkillEntityManager>
    {
        /// <inheritdoc/>
        public override void Update(Frame frame)
        {
            UpdateSkills(frame);
            UpdateProjectiles(frame);
            UpdateZones(frame);
        }

        void ISignalOnComponentAdded<Skills>.OnAdded(Frame frame, EntityRef entity, Skills* skills)
        {
            skills->Initialize(frame, entity);
        }

        void ISignalOnComponentRemoved<Skills>.OnRemoved(Frame frame, EntityRef entity, Skills* skills)
        {
            skills->Deinitialize(frame);
        }

        void ISignalOnComponentAdded<SkillProjectile>.OnAdded(Frame frame, EntityRef entity, SkillProjectile* projectile)
        {
            projectile->Initialize(frame, entity);
        }

        void ISignalOnComponentRemoved<SkillProjectile>.OnRemoved(Frame frame, EntityRef entity, SkillProjectile* projectile)
        {
            projectile->Deinitialize(frame);
        }

        void ISignalOnComponentAdded<SkillZone>.OnAdded(Frame frame, EntityRef entity, SkillZone* zone)
        {
            zone->Initialize(frame, entity);
        }

        void ISignalOnComponentRemoved<SkillZone>.OnRemoved(Frame frame, EntityRef entity, SkillZone* zone)
        {
            zone->Deinitialize(frame);
        }

        void ISignalOnComponentRemoved<SkillEntityManager>.OnRemoved(Frame frame, EntityRef entity, SkillEntityManager* skillEntityManager)
        {
            skillEntityManager->AutoDestroySkillEntities(frame);
        }

        private static void UpdateSkills(Frame frame)
        {
            ComponentFilterStruct<SkillsFilter> iterator = frame.Unsafe.FilterStruct<SkillsFilter>();
            iterator.UseCulling = true;

            SkillsFilter filter = default;

            while (iterator.Next(&filter))
            {
                try
                {
                    filter.Skills->Update(frame);
                }
                catch (System.Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        private static void UpdateProjectiles(Frame frame)
        {
            ComponentFilterStruct<SkillProjectileFilter> iterator = frame.Unsafe.FilterStruct<SkillProjectileFilter>();
            iterator.UseCulling = true;

            SkillProjectileFilter filter = default;

            while (iterator.Next(&filter))
            {
                try
                {
                    filter.Projectile->Update(frame);
                }
                catch (System.Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        private static void UpdateZones(Frame frame)
        {
            ComponentFilterStruct<SkillZoneFilter> iterator = frame.Unsafe.FilterStruct<SkillZoneFilter>();
            iterator.UseCulling = true;

            SkillZoneFilter filter = default;

            while (iterator.Next(&filter))
            {
                try
                {
                    filter.Zone->Update(frame);
                }
                catch (System.Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        private struct SkillsFilter
        {
            public EntityRef Entity;
            public Skills*   Skills;
        }

        private struct SkillProjectileFilter
        {
            public EntityRef        Entity;
            public SkillProjectile* Projectile;
        }

        private struct SkillZoneFilter
        {
            public EntityRef  Entity;
            public SkillZone* Zone;
        }
    }
}
