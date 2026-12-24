namespace Quantum.Addons.Skills
{
    using Godot;

    /// <summary>
    /// Pool that replaces instantiating and freeing the scenes of skill and aura view objects.
    /// </summary>
    /// <typeparam name="T">Type of the view object, <see cref="SkillViewObjectNode"/> or <see cref="AuraViewObjectNode"/>.</typeparam>
    public interface IViewObjectPool<T> where T : Node3D
    {
        /// <summary>
        /// Returns an instance of the scene, either reused or newly created, as a child of the parent with the transform applied.
        /// <see cref="ViewObjectScenes.Instantiate{T}"/> creates a new one, <see cref="ViewObjectScenes.Attach"/> places a reused one.
        /// </summary>
        /// <param name="scene">Scene of the instance. It is valid until the game is destroyed: use its <c>ResourcePath</c> as the key of instances kept for longer.</param>
        /// <param name="transform">Position and rotation of the instance relative to the parent. The instance keeps its own scale.</param>
        /// <param name="parent">Parent of the instance.</param>
        /// <returns>Instance of the scene, or null if none can be created.</returns>
        T Get(PackedScene scene, Transform3D transform, Node parent);

        /// <summary>
        /// Takes the instance back.
        /// The instance is already removed from its parent.
        /// </summary>
        /// <param name="viewObject">Instance returned by <see cref="Get"/>.</param>
        void Return(T viewObject);
    }
}
