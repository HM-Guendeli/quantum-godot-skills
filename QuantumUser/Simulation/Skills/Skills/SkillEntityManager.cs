namespace Quantum
{
    using Quantum.Collections;
    using Quantum.Addons.Skills;

    /// <summary>
    /// Component on the data entity of a skill that tracks the entities spawned by the skill.
    /// </summary>
    public unsafe partial struct SkillEntityManager
    {
        /// <summary>
        /// Destroys all tracked entities that have <see cref="SkillEntity.AutoDestroy"/> set. Called when the component is removed.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        internal void AutoDestroySkillEntities(Frame frame)
        {
            if (frame.TryResolveList(SkillEntities, out QList<EntityRef> skillEntities) == false)
                return;

            for (int i = skillEntities.Count - 1; i >= 0; --i)
            {
                EntityRef entity = skillEntities[i];
                if (frame.Exists(entity) == false || frame.DestroyPending(entity) || frame.Unsafe.TryGetPointer<SkillEntity>(entity, out SkillEntity* skillEntity) == false)
                {
                    skillEntities.RemoveAt(i);
                    continue;
                }

                if (skillEntity->AutoDestroy)
                {
                    skillEntities.RemoveAt(i);
                    frame.Destroy(entity);
                }
            }
        }

        /// <summary>
        /// Stops tracking the entities spawned by the given action and destroys those that have <see cref="SkillEntity.AutoDestroy"/> set.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="actionId">Index of the action in <see cref="SkillConfig.Actions"/>.</param>
        internal void AutoDestroySkillEntities(Frame frame, int actionId)
        {
            if (frame.TryResolveList(SkillEntities, out QList<EntityRef> skillEntities) == false)
                return;

            for (int i = skillEntities.Count - 1; i >= 0; --i)
            {
                EntityRef entity = skillEntities[i];
                if (frame.Exists(entity) == false || frame.DestroyPending(entity) || frame.Unsafe.TryGetPointer<SkillEntity>(entity, out SkillEntity* skillEntity) == false)
                {
                    skillEntities.RemoveAt(i);
                    continue;
                }

                if (skillEntity->ActionId == actionId)
                {
                    skillEntities.RemoveAt(i);

                    if (skillEntity->AutoDestroy)
                    {
                        frame.Destroy(entity);
                    }
                }
            }
        }
    }
}
