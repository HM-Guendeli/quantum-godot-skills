using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    public class DeactivateSkillCommand : DeterministicCommand
    {
        public SkillRef Skill;

        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref Skill);
        }
    }
}
