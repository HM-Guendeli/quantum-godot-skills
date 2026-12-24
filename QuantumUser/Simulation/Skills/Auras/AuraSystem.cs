namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// System that initializes, updates and deinitializes <see cref="Auras"/> components.
    /// </summary>
    public unsafe partial class AuraSystem : SystemMainThreadFilter<AuraSystem.Filter>, ISignalOnComponentAdded<Auras>, ISignalOnComponentRemoved<Auras>
    {
        /// <summary>
        /// Filter of entities with an <see cref="Auras"/> component.
        /// </summary>
        public struct Filter
        {
            /// <summary>
            /// Entity that owns the component.
            /// </summary>
            public EntityRef Entity;

            /// <summary>
            /// Pointer to the component.
            /// </summary>
            public Auras* Auras;
        }

        /// <inheritdoc/>
        public override void Update(Frame frame, ref Filter filter)
        {
            filter.Auras->Update(frame);
        }

        void ISignalOnComponentAdded<Auras>.OnAdded(Frame frame, EntityRef entity, Auras* auras)
        {
            auras->Initialize(frame, entity);
        }

        void ISignalOnComponentRemoved<Auras>.OnRemoved(Frame frame, EntityRef entity, Auras* auras)
        {
            auras->Deinitialize(frame);
        }
    }
}
