namespace Quantum.Addons.Skills
{
    using System.Collections.Generic;
    using Quantum;
    using Quantum.Collections;

    /// <summary>
    /// Extension methods for targets and target lists.
    /// </summary>
    public static partial class TargetExtensions
    {
        /// <summary>
        /// Finds targets and adds them to a Quantum list.
        /// </summary>
        /// <param name="target">Target that runs the search.</param>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="origin">Source the search starts from.</param>
        /// <param name="quantumTargets">List the found targets are added to.</param>
        /// <returns>True if the search succeeded. Most target types succeed only if they found a target.</returns>
        public static bool FindTargets(this SkillTarget target, Frame frame, SourceRef origin, QList<TargetRef> quantumTargets)
        {
            List<TargetRef> targets = TargetListPool.Get();

            try
            {
                bool result = target.FindTargets(frame, origin, targets);
                if (result)
                {
                    targets.CopyTo(quantumTargets);
                }

                return result;
            }
            finally
            {
                TargetListPool.Return(targets);
            }
        }

        /// <summary>
        /// Adds all targets to the destination list.
        /// </summary>
        /// <param name="origin">List to copy from.</param>
        /// <param name="destination">List to copy to.</param>
        public static void CopyTo(this List<TargetRef> origin, List<TargetRef> destination)
        {
            foreach (TargetRef target in origin)
            {
                destination.Add(target);
            }
        }

        /// <summary>
        /// Adds all targets to the destination list.
        /// </summary>
        /// <param name="origin">List to copy from.</param>
        /// <param name="destination">List to copy to.</param>
        public static void CopyTo(this List<TargetRef> origin, QList<TargetRef> destination)
        {
            foreach (TargetRef target in origin)
            {
                destination.Add(target);
            }
        }

        /// <summary>
        /// Adds all targets to the destination list.
        /// </summary>
        /// <param name="origin">List to copy from.</param>
        /// <param name="destination">List to copy to.</param>
        public static void CopyTo(this QList<TargetRef> origin, List<TargetRef> destination)
        {
            foreach (TargetRef target in origin)
            {
                destination.Add(target);
            }
        }

        /// <summary>
        /// Adds the targets that are not in the destination list yet.
        /// </summary>
        /// <param name="origin">List to copy from.</param>
        /// <param name="destination">List to copy to.</param>
        public static void MergeTo(this List<TargetRef> origin, List<TargetRef> destination)
        {
            foreach (TargetRef target in origin)
            {
                if (destination.Contains(target) == false)
                {
                    destination.Add(target);
                }
            }
        }

        /// <summary>
        /// Adds the targets that are not in the destination list yet.
        /// </summary>
        /// <param name="origin">List to copy from.</param>
        /// <param name="destination">List to copy to.</param>
        public static void MergeTo(this List<TargetRef> origin, QList<TargetRef> destination)
        {
            foreach (TargetRef target in origin)
            {
                if (destination.Contains(target) == false)
                {
                    destination.Add(target);
                }
            }
        }

        /// <summary>
        /// Adds the targets that are not in the destination list yet.
        /// </summary>
        /// <param name="origin">List to copy from.</param>
        /// <param name="destination">List to copy to.</param>
        public static void MergeTo(this QList<TargetRef> origin, List<TargetRef> destination)
        {
            foreach (TargetRef target in origin)
            {
                if (destination.Contains(target) == false)
                {
                    destination.Add(target);
                }
            }
        }
    }
}
