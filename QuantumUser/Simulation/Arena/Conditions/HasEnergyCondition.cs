using System;
using UnityEngine.Scripting;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Checks if the owner has at least <see cref="Amount"/> energy. Fails with <see cref="SkillResult.InsufficientEnergy"/> otherwise. The energy is not spent.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class HasEnergyCondition : FilteredSkillCondition
    {
        /// <summary>
        /// Energy the owner needs.
        /// </summary>
        [InspectorTooltip]
        public int Amount;

        public override string GetDescription() => $"Has {Amount} Energy";

        protected override unsafe SkillResult IsValid(SkillContext context, int conditionId)
        {
            if (context.Frame.Unsafe.TryGetPointer(context.Owner, out Attributes* attributes) == false)
                return SkillResult.MissingComponent;

            return attributes->CurrentEnergy >= Amount ? SkillResult.Success : SkillResult.InsufficientEnergy;
        }
    }
}
