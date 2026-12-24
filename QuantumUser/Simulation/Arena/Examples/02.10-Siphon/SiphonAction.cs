using System;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;
using UnityEngine;

namespace Quantum
{
    /// <summary>
    /// Drains health from a target while the skill is active. On activation it picks the target, every tick it damages the target and heals the owner by the health drained.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class SiphonAction : SkillAction
    {
        /// <summary>
        /// Damage dealt to the target every tick.
        /// </summary>
        [InspectorTooltip]
        public FP DamagePerTick;

        /// <summary>
        /// Target picked on activation, the first one found is drained.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillTarget Target;

        public override string GetDescription() => $"Siphon Skill Action";

        internal override void Activate(SkillContext context, int actionId)
        {
            if (Target == null)
                return;

            if (Target.FindTarget(context.Frame, context.Skill, out TargetRef target))
            {
                SiphonData* data = context.GetOrAddSkillData<SiphonData>();
                data->Target  = target.Entity;
                data->Drained = default;
            }
        }

        internal override void Tick(SkillContext context, int actionId)
        {
            Frame frame = context.Frame;

            if (frame.Unsafe.TryGetPointer(context.Skill->DataEntity, out SiphonData* data) == false)
                return;
            if (frame.Unsafe.TryGetPointer(data->Target, out Attributes* targetAttributes) == false)
                return;

            FP health = targetAttributes->CurrentHealth;

            targetAttributes->Damage(frame, context.Skill, DamagePerTick);

            FP drained = health - targetAttributes->CurrentHealth;
            if (drained <= 0)
                return;

            data->Drained += drained;

            if (frame.Unsafe.TryGetPointer(context.Owner, out Attributes* ownerAttributes))
            {
                ownerAttributes->EnterCombat();
                ownerAttributes->Heal(frame, context.Skill, drained);
            }
        }
    }
}
