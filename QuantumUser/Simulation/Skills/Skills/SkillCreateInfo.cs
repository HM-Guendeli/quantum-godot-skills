namespace Quantum
{
    /// <summary>
    /// Describes a skill that waits to be created, see <see cref="Skills.Pending"/>.
    /// </summary>
    public partial struct SkillCreateInfo
    {
        /// <summary>
        /// Activates the skill right after it is created.
        /// </summary>
        internal bool Activate { get => HasFlag(1 << 0); set => SetFlag(1 << 0, value); }

        /// <summary>
        /// True if <see cref="Index"/> holds the position the skill is inserted at.
        /// </summary>
        internal bool HasIndex { get => HasFlag(1 << 1); set => SetFlag(1 << 1, value); }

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
