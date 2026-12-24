namespace Quantum
{
    using System;

    /// <summary>
    /// Reference to a skill. Consists of the owner entity and an id that is unique within the owner.
    /// </summary>
    public unsafe partial struct SkillRef : IEquatable<SkillRef>
    {
        /// <summary>
        /// Default reference, not set.
        /// </summary>
        public static readonly SkillRef None = default;

        /// <summary>
        /// Creates a reference from its parts.
        /// </summary>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="id">Id of the skill.</param>
        public SkillRef(EntityRef owner, int id)
        {
            Owner = owner;
            Id    = id;
        }

        /// <summary>
        /// True if the reference has a valid owner and id. The skill itself may no longer exist.
        /// </summary>
        public bool IsValid => Id > 0 && Owner.IsValid;

        /// <summary>
        /// Returns whether both references point to the same skill.
        /// </summary>
        /// <param name="other">Reference to compare with.</param>
        /// <returns>True if both references point to the same skill.</returns>
        public bool Equals(SkillRef other)
        {
            return Owner == other.Owner && Id == other.Id;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is SkillRef other && Equals(other);
        }

        /// <summary>
        /// Returns whether both values are equal.
        /// </summary>
        public static bool operator ==(SkillRef ref1, SkillRef ref2) => ref1.Equals(ref2);

        /// <summary>
        /// Returns whether the values are not equal.
        /// </summary>
        public static bool operator !=(SkillRef ref1, SkillRef ref2) => ref1.Equals(ref2) == false;

        /// <summary>
        /// Returns the reference of the skill.
        /// </summary>
        public static implicit operator SkillRef(Skill skill) => skill.Reference;

        /// <summary>
        /// Returns the reference of the skill.
        /// </summary>
        public static implicit operator SkillRef(Skill* skill) => skill->Reference;
    }
}
