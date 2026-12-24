using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Quantum.Addons.Skills;
using UnityEngine;

namespace Quantum
{
    /// <summary>
    /// Applies <see cref="Effects"/> to the targets found around the source, except the instigator.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class SpreadAuraEffect : SkillEffect
    {
        /// <summary>
        /// Target searched with the source as the origin. The instigator is never included.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillTarget Target;

        /// <summary>
        /// Effects applied to the targets found, for example adding an aura.
        /// </summary>
        [SerializeReference, InspectorTooltip]
        public SkillEffect[] Effects = Array.Empty<SkillEffect>();

        public override string GetDescription() => "Spread Aura";

        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            if (Target == null || Effects == null || Effects.Length == 0)
                return;

            List<TargetRef> spreadTargets = TargetListPool.Get();

            try
            {
                Target.FindTargets(frame, source, spreadTargets);

                EntityRef instigatorEntity = source.GetInstigator(frame).Entity;

                for (int i = spreadTargets.Count - 1; i >= 0; --i)
                {
                    if (spreadTargets[i] == instigatorEntity)
                    {
                        spreadTargets.RemoveAt(i);
                    }
                }

                for (int i = 0, count = Effects.Length; i < count; ++i)
                {
                    SkillEffect effect = Effects[i];
                    if (effect == null)
                        continue;

                    effect.Process(frame, source, spreadTargets);
                }
            }
            finally
            {
                TargetListPool.Return(spreadTargets);
            }
        }
    }
}
