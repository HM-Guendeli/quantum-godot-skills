namespace Quantum
{
    public partial struct Skill
    {
        public bool IsStance => Group == (int)ESkillGroup.Stance;
    }
}
