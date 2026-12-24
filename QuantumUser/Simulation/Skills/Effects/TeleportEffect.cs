namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.Scripting;
    using UnityEngine;
    using Quantum;

    /// <summary>
    /// Teleports all targets to a destination. The targets and the destination must be in the same dimension, 2D or 3D.
    /// </summary>
    [Serializable][Preserve]
    public unsafe partial class TeleportEffect : SkillEffect
    {
        /// <summary>
        /// Where the targets of the effect are teleported to.
        /// If more destinations are provided, the targets are distributed among them in order.
        /// </summary>
        [SerializeReference, Required, InspectorTooltip]
        public SkillTarget Destination;

        /// <summary>
        /// Also applies the rotation of the <see cref="Destination"/>.
        /// </summary>
        [InspectorTooltip]
        public bool SetRotation;

        /// <inheritdoc/>
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            List<TargetRef> destinations = TargetListPool.Get();

            try
            {
                Destination.FindTargets(frame, source, destinations);

                if (destinations.Count > 0)
                {
                    for (int i = 0, count = targets.Count; i < count; ++i)
                    {
                        TargetRef destination = destinations[i % destinations.Count];
                        destination.Teleport(frame, targets[i], true, SetRotation);
                    }
                }
            }
            finally
            {
                TargetListPool.Return(destinations);
            }
        }
    }
}
