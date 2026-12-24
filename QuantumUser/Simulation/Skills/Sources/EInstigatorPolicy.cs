namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// Selects the source that is used as an instigator, for example of an added aura or a spawned entity.
    /// </summary>
    public enum EInstigatorPolicy
    {
        /// <summary>
        /// No instigator.
        /// </summary>
        None = 0,

        /// <summary>
        /// The source itself, for example the skill or the aura that applies an effect.
        /// </summary>
        Source = 1,

        /// <summary>
        /// The entity of the source, for example the entity that owns the skill.
        /// </summary>
        SourceEntity = 2,

        /// <summary>
        /// The instigator of the source, for example the skill that added the aura which applies the effect.
        /// </summary>
        Instigator = 3,

        /// <summary>
        /// The entity of the instigator of the source, for example the entity that owns the skill that added the aura which applies the effect.
        /// </summary>
        InstigatorEntity = 4,

        /// <summary>
        /// The target itself, for example the entity spawned by an action.
        /// </summary>
        Target = 5,

        /// <summary>
        /// The entity of the target, for example the entity an aura is added to.
        /// </summary>
        TargetEntity = 6,
    }

    /// <summary>
    /// Extension methods of <see cref="EInstigatorPolicy"/>.
    /// </summary>
    public static partial class InstigatorPolicyExtensions
    {
        /// <summary>
        /// Returns the instigator selected by the policy.
        /// </summary>
        /// <param name="policy">Policy to resolve.</param>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="source">Source that applies the effect.</param>
        /// <param name="target">Target of the effect.</param>
        /// <returns>Instigator selected by the policy, <see cref="SourceRef.None"/> for <see cref="EInstigatorPolicy.None"/>.</returns>
        public static SourceRef Resolve(this EInstigatorPolicy policy, Frame frame, SourceRef source, SourceRef target)
        {
            switch (policy)
            {
                case EInstigatorPolicy.None:             return SourceRef.None;
                case EInstigatorPolicy.Source:           return source;
                case EInstigatorPolicy.SourceEntity:     return source.Entity;
                case EInstigatorPolicy.Instigator:       return source.GetInstigator(frame);
                case EInstigatorPolicy.InstigatorEntity: return source.GetInstigator(frame).Entity;
                case EInstigatorPolicy.Target:           return target;
                case EInstigatorPolicy.TargetEntity:     return target.Entity;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(policy), policy, null);
            }
        }
    }
}
