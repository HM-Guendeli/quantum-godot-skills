namespace Quantum
{
    using Quantum.Addons.Skills;

    /// <summary>
    /// Component that links an entity to the skill that spawned it. Added by <see cref="SpawnEntityAction"/>.
    /// </summary>
    public unsafe partial struct SkillEntity
    {
        /// <summary>
        /// If set, the entity is destroyed when the skill that spawned it deactivates.
        /// </summary>
        public bool AutoDestroy { get => HasFlag(1 << 0); internal set => SetFlag(1 << 0, value); }

        private bool HasFlag(byte flag)
        {
            return (Flags & flag) == flag;
        }

        private void SetFlag(byte flag, bool value)
        {
            if (value)
            {
                Flags |= flag;
            }
            else
            {
                Flags &= (byte)~flag;
            }
        }
    }
}
