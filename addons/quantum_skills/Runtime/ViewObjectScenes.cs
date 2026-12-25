namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using Godot;
    using Quantum;

    /// <summary>
    /// Loads and instantiates the scenes named by <see cref="SkillViewObject.Scene"/> and <see cref="AuraViewObject.Scene"/>.
    /// Each scene is loaded once, ahead by <see cref="Preload"/> or on its first spawn, and kept until a game is destroyed.
    /// Like <see cref="EntityViewManager"/> it owns its scenes: they are loaded past Godot's resource cache and disposed here, because a cached scene
    /// that only its C# wrapper keeps alive can crash a later load once the wrapper is collected. Main thread only.
    /// </summary>
    public static class ViewObjectScenes
    {
        // A null scene is one that failed to load: it was logged and is not tried again.
        private static readonly Dictionary<string, PackedScene> _scenes = new Dictionary<string, PackedScene>();
        private static IDisposable _subscription;

        /// <summary>
        /// Loads a scene before its first spawn. Takes about 10 ms, so call it while the player waits, or once per frame as <see cref="SkillsPreloader"/> does.
        /// A path without a scene is ignored here, <see cref="Get"/> logs it.
        /// </summary>
        /// <remarks>
        /// Not on a thread: Godot .NET fails now and then if a resource is used while the thread that loaded it still releases it ("Handle is not initialized").
        /// </remarks>
        /// <param name="path">Path of the scene, "uid://" or "res://".</param>
        public static void Preload(string path)
        {
            if (string.IsNullOrEmpty(path) || _scenes.ContainsKey(path) || ResourceLoader.Exists(path) == false)
                return;

            Subscribe();

            Resource resource = ResourceLoader.Load(path, cacheMode: ResourceLoader.CacheMode.Ignore);
            if (resource is PackedScene scene)
            {
                _scenes.Add(path, scene);
            }
            else
            {
                resource?.Dispose();
            }
        }

        /// <summary>
        /// Returns the scene, or null if the path is empty or not a scene. The error, or the warning for a missing file, is logged once per path and game.
        /// </summary>
        /// <param name="path">Path of the scene, "uid://" or "res://".</param>
        /// <param name="config">Config that names the scene, for the error.</param>
        public static PackedScene Get(string path, AssetObject config)
        {
            // An empty path is an error of the config, so it is remembered per config.
            string key = string.IsNullOrEmpty(path) ? $"empty:{config.Guid.Value}" : path;

            if (_scenes.TryGetValue(key, out PackedScene scene))
                return scene;

            Subscribe();

            if (string.IsNullOrEmpty(path))
            {
                Log.Error($"{config.GetType().Name} \"{config.Path}\" has a view object without a scene.");
            }
            else if (ResourceLoader.Exists(path) == false)
            {
                // Only the object is missing, the skill works.
                Log.Warn($"{config.GetType().Name} \"{config.Path}\" has a view object with the scene \"{path}\", which does not exist.");
            }
            else
            {
                Resource resource = ResourceLoader.Load(path, cacheMode: ResourceLoader.CacheMode.Ignore);
                scene = resource as PackedScene;

                if (scene == null)
                {
                    resource?.Dispose();
                    Log.Error($"{config.GetType().Name} \"{config.Path}\" has a view object with the scene \"{path}\", which does not load as a {nameof(PackedScene)}.");
                }
            }

            _scenes.Add(key, scene);
            return scene;
        }

        /// <summary>
        /// Instantiates the scene as a child of the parent. Returns null and logs an error if its root node has another script than <typeparamref name="T"/>.
        /// </summary>
        /// <param name="scene">Scene to instantiate.</param>
        /// <param name="transform">Position and rotation relative to the parent. The instance keeps the scale of its scene.</param>
        /// <param name="parent">Parent of the instance.</param>
        public static T Instantiate<T>(PackedScene scene, Godot.Transform3D transform, Node parent) where T : Node3D
        {
            Node node = scene.Instantiate();
            if (node is not T viewObject)
            {
                Log.Error($"The root of the view object scene \"{scene.ResourcePath}\" is not a {typeof(T).Name}.");
                node?.Free();
                return null;
            }

            Attach(viewObject, transform, parent);
            return viewObject;
        }

        /// <summary>
        /// Places a node without a parent and adds it to the parent, so the transform is already set when the node enters the tree.
        /// </summary>
        /// <param name="node">Node to add.</param>
        /// <param name="transform">Position and rotation relative to the parent. The node keeps its own scale.</param>
        /// <param name="parent">New parent of the node.</param>
        public static void Attach(Node3D node, Godot.Transform3D transform, Node parent)
        {
            node.Position   = transform.Origin;
            node.Quaternion = transform.Basis.GetRotationQuaternion();

            parent.AddChild(node);
        }

        /// <summary>
        /// Unloads the scenes. Called when a game is destroyed. Spawned objects are not affected.
        /// </summary>
        public static void Clear()
        {
            foreach (PackedScene scene in _scenes.Values)
            {
                scene?.Dispose();
            }

            _scenes.Clear();
        }

        private static void Subscribe()
        {
            _subscription ??= QuantumCallback.SubscribeManual<CallbackGameDestroyed>(_ => Clear());
        }
    }
}
