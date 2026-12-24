namespace Quantum.Prototypes
{
    using Quantum.Addons.Skills;
    using Quantum.Collections;

    /// <summary>
    /// Prototype of the <see cref="Auras"/> component.
    /// </summary>
    public unsafe partial class AurasPrototype
    {
        /// <summary>
        /// Auras the entity starts with. The entity is their instigator.
        /// </summary>
        [InspectorTooltip]
        public AssetRef<AuraConfig>[] Auras;

        partial void MaterializeUser(Frame frame, ref Quantum.Auras result, in PrototypeMaterializationContext context)
        {
            if (Auras == null || Auras.Length <= 0)
                return;

            QList<Aura> pending = frame.AllocateList<Aura>(Auras.Length);

            for (int i = 0, count = Auras.Length; i < count; ++i)
            {
                AuraConfig auraConfig = frame.FindAsset(Auras[i]);
                if (ReferenceEquals(auraConfig, null))
                {
                    Log.Error($"{nameof(auraConfig)} is not set or not found at {nameof(Auras)}[{i}], skipping...");
                    continue;
                }

                pending.Add(Aura.Create(default, auraConfig, context.Entity, default));
            }

            result.Pending = pending;
        }
    }
}
