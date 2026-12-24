namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using UnityEngine;
    using Quantum;

    /// <summary>
    /// Combines the results of multiple targets. Each result is included only once.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class CompositeTarget : SkillTarget
    {
        /// <summary>
        /// Targets to combine.
        /// </summary>
        [SerializeReference, Required, InspectorTooltip]
        public SkillTarget[] Targets = Array.Empty<SkillTarget>();

        /// <summary>
        /// If enabled, all <see cref="Targets"/> have to find something, otherwise nothing is selected. If disabled, the targets that find nothing are skipped.
        /// </summary>
        [InspectorTooltip]
        public bool RequireAll;

        /// <inheritdoc/>
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("◑", "Composite Target"));
        }

        /// <inheritdoc/>
        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            bool            hasTarget     = false;
            List<TargetRef> localTargets  = TargetListPool.Get();
            List<TargetRef> globalTargets = TargetListPool.Get();

            try
            {
                for (int i = 0; i < Targets.Length; ++i)
                {
                    SkillTarget target = Targets[i];
                    if (target == null)
                    {
                        Log.Error($"[{frame.Number}] {nameof(CompositeTarget)} has an invalid target at {nameof(Targets)}[{i}].");
                        continue;
                    }

                    localTargets.Clear();

                    if (target.FindTargets(frame, origin, localTargets))
                    {
                        hasTarget = true;
                        localTargets.MergeTo(globalTargets);
                    }
                    else
                    {
                        if (RequireAll)
                            return false;
                    }
                }

                globalTargets.MergeTo(targets);

                return hasTarget;
            }
            finally
            {
                TargetListPool.Return(localTargets);
                TargetListPool.Return(globalTargets);
            }
        }
    }
}
