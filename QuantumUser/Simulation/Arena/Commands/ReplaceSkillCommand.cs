using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    public class ReplaceSkillCommand : DeterministicCommand
    {
        public SkillRef              Skill;
        public AssetRef<SkillConfig> Config;

        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref Skill);
            stream.Serialize(ref Config);
        }
    }
}
