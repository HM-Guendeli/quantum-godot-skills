namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using Quantum;

    /// <summary>
    /// Base class of targets. A target finds entities or positions relative to an origin.
    /// </summary>
    [Serializable]
    public abstract unsafe partial class SkillTarget : SkillModule
    {
        /// <summary>
        /// Finds targets and adds them to the list.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="origin">Source the search starts from.</param>
        /// <param name="targets">List the found targets are added to.</param>
        /// <returns>True if the search succeeded. Most target types succeed only if they found a target.</returns>
        public abstract bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets);

        /// <summary>
        /// Finds the first target.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="origin">Source the search starts from.</param>
        /// <param name="target">First found target, or <see cref="TargetRef.None"/>.</param>
        /// <returns>True if a target was found.</returns>
        public bool FindTarget(Frame frame, SourceRef origin, out TargetRef target)
        {
            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                if (FindTargets(frame, origin, targets) && targets.Count > 0)
                {
                    target = targets[0];
                    return true;
                }
            }
            finally
            {
                TargetListPool.Return(targets);
            }

            target = TargetRef.None;
            return false;
        }
    }
}
