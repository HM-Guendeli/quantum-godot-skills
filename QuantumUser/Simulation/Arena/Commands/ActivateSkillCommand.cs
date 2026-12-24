using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    public class ActivateSkillCommand : DeterministicCommand
    {
        public SkillRef  Skill;
        public FPVector3 Position;

        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref Skill);
            stream.Serialize(ref Position);
        }
    }
}
