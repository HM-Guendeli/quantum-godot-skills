using Quantum;

namespace SkillsArena
{
    public unsafe class AttributesSystem : SystemMainThreadFilter<AttributesSystem.Filter>
    {
        public struct Filter
        {
            public EntityRef   Entity;
            public Attributes* Attributes;
        }

        public override void Update(Frame frame, ref Filter filter)
        {
            filter.Attributes->Update(frame);
        }
    }
}
