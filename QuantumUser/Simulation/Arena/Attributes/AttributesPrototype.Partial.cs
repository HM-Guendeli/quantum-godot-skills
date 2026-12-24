namespace Quantum.Prototypes
{
    public unsafe partial class AttributesPrototype
    {
        partial void MaterializeUser(Frame frame, ref Quantum.Attributes result, in PrototypeMaterializationContext context)
        {
            result.Entity = context.Entity;
            result.Reset();
        }
    }
}
