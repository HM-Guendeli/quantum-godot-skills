namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using Quantum;

    /// <summary>
    /// Base class of skill effects. An effect is applied by a source to a list of targets.
    /// </summary>
    [Serializable]
    public abstract partial class SkillEffect : SkillModule
    {
        /// <summary>
        /// Applies the effect to the targets.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="source">Source that applies the effect, for example a skill / aura / entity.</param>
        /// <param name="targets">Targets of the effect.</param>
        internal abstract void Process(Frame frame, SourceRef source, List<TargetRef> targets);
    }
}
