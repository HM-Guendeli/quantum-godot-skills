namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using UnityEngine;
    using Quantum;

    /// <summary>
    /// Spawns an entity when the skill becomes active and links it to the skill.
    /// With <see cref="Locations"/> set, one entity is spawned at every location.
    /// If <see cref="AutoDestroy"/> is enabled, all spawned entities are destroyed when the skill deactivates.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class SpawnEntityAction : SkillAction
    {
        /// <summary>
        /// Prototype of the entity spawned at the <see cref="Locations"/>.
        /// </summary>
        [Required, InspectorTooltip]
        public AssetRef<EntityPrototype> Prototype;

        /// <summary>
        /// Target that provides the spawn locations, one <see cref="Prototype"/> entity is spawned at each of them.
        /// If not set, a single entity is spawned at the position of the entity that owns this skill.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillTarget Locations;

        /// <summary>
        /// Destroys all entities spawned by this action when the skill deactivates.
        /// A skill with a <see cref="SkillConfig.Duration"/> of 0 deactivates in the frame it activates, so the entities are destroyed right after they are spawned.
        /// </summary>
        [InspectorTooltip]
        public bool AutoDestroy = true;

        /// <summary>
        /// Selects the instigator stored in the <see cref="SourceLink"/> on the spawned entity.
        /// </summary>
        [InspectorTooltip(default, true, true)]
        public EInstigatorPolicy InstigatorPolicy = EInstigatorPolicy.Instigator;

        /// <summary>
        /// Effects applied to every spawned entity.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] OnSpawnEffects = Array.Empty<SkillEffect>();

        /// <inheritdoc/>
        internal override void Activate(SkillContext context, int actionId)
        {
            if (Locations == null)
            {
                EntityRef entity = context.Frame.Create(Prototype);
                TeleportToOwner(context, entity);
                Register(context, actionId, entity);
                return;
            }

            List<TargetRef> locations = TargetListPool.Get();

            try
            {
                Locations.FindTargets(context.Frame, context.Skill, locations);

                for (int i = 0, count = locations.Count; i < count; ++i)
                {
                    EntityRef entity = context.Frame.Create(Prototype);
                    locations[i].Teleport(context.Frame, entity);
                    Register(context, actionId, entity);
                }
            }
            finally
            {
                TargetListPool.Return(locations);
            }
        }

        /// <inheritdoc/>
        internal override void Deactivate(SkillContext context, int actionId)
        {
            if (context.TryGetSkillData<SkillEntityManager>(out SkillEntityManager* manager))
            {
                manager->AutoDestroySkillEntities(context.Frame, actionId);
            }
        }

        private static void TeleportToOwner(SkillContext context, EntityRef entity)
        {
            if (context.Frame.Unsafe.TryGetPointer(entity,  out Transform2D* entityTransform2D) && context.Frame.Unsafe.TryGetPointer(context.Owner,  out Transform2D* ownerTransform2D))
            {
                entityTransform2D->Teleport(context.Frame, ownerTransform2D->Position, ownerTransform2D->Rotation);
            }

            if (context.Frame.Unsafe.TryGetPointer(entity,  out Transform3D* entityTransform3D) && context.Frame.Unsafe.TryGetPointer(context.Owner,  out Transform3D* ownerTransform3D))
            {
                entityTransform3D->Teleport(context.Frame, ownerTransform3D->Position, ownerTransform3D->Rotation);
            }
        }

        private void Register(SkillContext context, int actionId, EntityRef entity)
        {
            SourceRef source = context.Skill;
            source.LinkTo(context.Frame, entity, InstigatorPolicy);

            if (context.Frame.Unsafe.TryGetPointer(entity, out SkillEntity* skillEntity))
            {
                skillEntity->Skill       = context.Skill;
                skillEntity->ActionId    = actionId;
                skillEntity->AutoDestroy = AutoDestroy;
            }
            else
            {
                SkillEntity newSkillEntity = default;
                newSkillEntity.Skill       = context.Skill;
                newSkillEntity.ActionId    = actionId;
                newSkillEntity.AutoDestroy = AutoDestroy;

                context.Frame.Add(entity, newSkillEntity);
            }

            SkillEntityManager* manager = context.GetOrAddSkillData<SkillEntityManager>();
            context.Frame.ResolveList(manager->SkillEntities).Add(entity);

            ProcessSpawnEffects(context, entity);
        }

        private void ProcessSpawnEffects(SkillContext context, EntityRef entity)
        {
            if (OnSpawnEffects == null || OnSpawnEffects.Length == 0)
                return;

            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                targets.Add(entity);

                for (int i = 0, count = OnSpawnEffects.Length; i < count; ++i)
                {
                    SkillEffect effect = OnSpawnEffects[i];
                    if (effect == null)
                        continue;

                    effect.Process(context.Frame, context.Skill, targets);
                }
            }
            finally
            {
                TargetListPool.Return(targets);
            }
        }
    }
}
