namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using Godot;

    /// <summary>
    /// Keeps returned view objects out of the tree and reuses them, by scene. It holds at most as many instances of a scene as were spawned at the same time.
    /// The scripts of a reused object get <c>_EnterTree</c> and <c>Initialized</c> again, but not <c>_Ready</c>: they have to reset what they changed. Main thread only.
    /// </summary>
    /// <remarks>
    /// Quantum Godot: Unity's addon only has the interface. <see cref="SkillsPreloader"/> sets one for the views of a level.
    /// </remarks>
    public sealed class ViewObjectPool<T> : IViewObjectPool<T> where T : Node3D
    {
        private readonly Dictionary<string, Stack<T>> _instances = new Dictionary<string, Stack<T>>(StringComparer.Ordinal);

        /// <inheritdoc/>
        public T Get(PackedScene scene, Transform3D transform, Node parent)
        {
            if (_instances.TryGetValue(scene.ResourcePath, out Stack<T> instances))
            {
                while (instances.TryPop(out T viewObject))
                {
                    if (GodotObject.IsInstanceValid(viewObject))
                    {
                        ViewObjectScenes.Attach(viewObject, transform, parent);
                        return viewObject;
                    }
                }
            }

            return ViewObjectScenes.Instantiate<T>(scene, transform, parent);
        }

        /// <inheritdoc/>
        public void Return(T viewObject)
        {
            string path = viewObject.SceneFilePath;
            if (string.IsNullOrEmpty(path))
            {
                viewObject.QueueFree();
                return;
            }

            if (_instances.TryGetValue(path, out Stack<T> instances) == false)
            {
                instances = new Stack<T>();
                _instances.Add(path, instances);
            }

            instances.Push(viewObject);
        }

        /// <summary>
        /// Frees the instances in the pool. Spawned objects are not affected.
        /// </summary>
        public void Clear()
        {
            foreach (Stack<T> instances in _instances.Values)
            {
                foreach (T viewObject in instances)
                {
                    if (GodotObject.IsInstanceValid(viewObject))
                    {
                        viewObject.Free();
                    }
                }
            }

            _instances.Clear();
        }
    }
}
