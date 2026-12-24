using System.Collections.Generic;
using Photon.Deterministic;

namespace Quantum
{
    public static partial class DeterministicCommandSetup
    {
        // Quantum Godot: called by AddCommandFactoriesUser in User/CommandSetup.User.cs.

        /// <summary>
        /// Registers the commands of the Quantum Skills Arena sample.
        /// </summary>
        public static void RegisterArenaCommands(ICollection<IDeterministicCommandFactory> factories)
        {
            factories.Add(new DeterministicCommandPool<ActivateSkillCommand>());
            factories.Add(new DeterministicCommandPool<DeactivateSkillCommand>());
            factories.Add(new DeterministicCommandPool<ReplaceSkillCommand>());
        }
    }
}
