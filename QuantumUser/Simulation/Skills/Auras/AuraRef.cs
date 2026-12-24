namespace Quantum
{
    using System;

    /// <summary>
    /// Reference to an aura. Consists of the owner entity and an id that is unique within the owner.
    /// </summary>
    public unsafe partial struct AuraRef : IEquatable<AuraRef>
    {
        /// <summary>
        /// Default reference, not set.
        /// </summary>
        public static readonly AuraRef None = default;

        /// <summary>
        /// Creates a reference from its parts.
        /// </summary>
        /// <param name="owner">Entity that owns the aura.</param>
        /// <param name="id">Id of the aura.</param>
        public AuraRef(EntityRef owner, int id)
        {
            Owner = owner;
            Id    = id;
        }

        /// <summary>
        /// True if the reference has a valid owner and id. The aura itself may no longer exist.
        /// </summary>
        public bool IsValid => Id > 0 && Owner.IsValid;

        /// <summary>
        /// Returns whether both references point to the same aura.
        /// </summary>
        /// <param name="other">Reference to compare with.</param>
        /// <returns>True if both references point to the same aura.</returns>
        public bool Equals(AuraRef other)
        {
            return Owner == other.Owner && Id == other.Id;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is AuraRef other && Equals(other);
        }

        /// <summary>
        /// Returns whether both values are equal.
        /// </summary>
        public static bool operator ==(AuraRef ref1, AuraRef ref2) => ref1.Equals(ref2);

        /// <summary>
        /// Returns whether the values are not equal.
        /// </summary>
        public static bool operator !=(AuraRef ref1, AuraRef ref2) => ref1.Equals(ref2) == false;

        /// <summary>
        /// Returns the reference of the aura.
        /// </summary>
        public static implicit operator AuraRef(Aura aura) => aura.Reference;

        /// <summary>
        /// Returns the reference of the aura.
        /// </summary>
        public static implicit operator AuraRef(Aura* aura) => aura->Reference;
    }
}
