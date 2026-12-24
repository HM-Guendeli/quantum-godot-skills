namespace Quantum
{
    using Quantum.Addons.Skills;

    /// <summary>
    /// Result code of a skill operation. Converts implicitly to and from bool and int.
    /// </summary>
    /// <remarks>
    /// <see cref="Success"/> is 0, every other value is a failure reason. The struct is partial and can be extended with game specific codes.
    /// </remarks>
    public partial struct SkillResult : System.IEquatable<SkillResult>
    {
        // General

        /// <summary>
        /// The operation succeeded.
        /// </summary>
        public const int Success = 0;

        /// <summary>
        /// The operation failed without a specific reason.
        /// </summary>
        public const int Fail = -1;

        /// <summary>
        /// A condition or an action is not configured correctly.
        /// </summary>
        public const int InvalidConfiguration = -2;

        // Skill

        /// <summary>
        /// The skill has been removed.
        /// </summary>
        public const int Destroyed = 10;

        /// <summary>
        /// The skill is not idle, it is already activating, active or deactivating.
        /// </summary>
        public const int NotReady = 11;

        /// <summary>
        /// The skill is not active.
        /// </summary>
        public const int NotActive = 12;

        /// <summary>
        /// The skill has no charges left.
        /// </summary>
        public const int NoCharges = 13;

        /// <summary>
        /// No valid target was found.
        /// </summary>
        public const int NoTargets = 14;

        /// <summary>
        /// The skill is on cooldown.
        /// </summary>
        public const int OnCooldown = 15;

        /// <summary>
        /// The skill was interrupted while activating or active.
        /// </summary>
        public const int Interrupted = 16;

        // Skills

        /// <summary>
        /// The skill was not found.
        /// </summary>
        public const int MissingSkill = 30;

        /// <summary>
        /// The skill was deactivated by another skill of its group, see <see cref="SkillConfig.GroupTakeover"/>.
        /// </summary>
        public const int GroupTakeover = 31;

        /// <summary>
        /// Another skill of the same group is activating or active.
        /// </summary>
        public const int BlockedByGroup = 32;

        /// <summary>
        /// The global cooldown is running.
        /// </summary>
        public const int OnGlobalCooldown = 33;

        // Other

        /// <summary>
        /// A required component is missing on the entity.
        /// </summary>
        public const int MissingComponent = 50;

        /// <summary>
        /// The entity has a component it must not have.
        /// </summary>
        public const int BlockedByComponent = 51;

        /// <summary>
        /// The entity does not have a required aura.
        /// </summary>
        public const int MissingRequiredAura = 52;

        /// <summary>
        /// The entity does not have a required skill.
        /// </summary>
        public const int MissingRequiredSkill = 53;

        /// <summary>
        /// A required skill is not active.
        /// </summary>
        public const int RequiredSkillNotActive = 54;

        /// <summary>
        /// Converts true to <see cref="Success"/> and false to <see cref="Fail"/>.
        /// </summary>
        public static implicit operator SkillResult(bool result) => new SkillResult() { Code = result ? Success : Fail };

        /// <summary>
        /// Returns true if the result is <see cref="Success"/>.
        /// </summary>
        public static implicit operator bool(SkillResult result) => result.Code == Success;

        /// <summary>
        /// Creates a result from a code.
        /// </summary>
        public static implicit operator SkillResult(int code) => new SkillResult() { Code = code };

        /// <summary>
        /// Returns the code of the result.
        /// </summary>
        public static implicit operator int(SkillResult result) => result.Code;

        /// <summary>
        /// Returns whether both results have the same code.
        /// </summary>
        /// <param name="other">Result to compare with.</param>
        /// <returns>True if both results have the same code.</returns>
        public bool Equals(SkillResult other)
        {
            return Code == other.Code;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is SkillResult other && Equals(other);
        }
    }
}
