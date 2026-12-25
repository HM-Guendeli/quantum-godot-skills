namespace Quantum.Addons.Skills
{
    using System;
    using System.Collections.Generic;
    using Godot;
    using Quantum;

    /// <summary>
    /// Node of a level that loads the scenes of all skills and auras when the level opens, one per frame, so the first use of a skill does not wait for the disk, and reuses their view objects.
    /// Without it, scenes load on their first spawn, and view objects are instantiated and freed. A game with many more skills than a match uses calls <see cref="ViewObjectScenes.Preload"/> for those it needs instead.
    /// </summary>
    [GlobalClass]
    public sealed partial class SkillsPreloader : Node
    {
        /// <summary>
        /// Also loads the entity views in the asset index: projectiles, zones and characters.
        /// </summary>
        [Export] public bool EntityViews = true;

        /// <summary>
        /// Reuses view objects with a <see cref="ViewObjectPool{T}"/>. Turn it off if the scripts of the scenes do not support to be spawned again.
        /// </summary>
        [Export] public bool Pooling = true;

        private readonly Queue<string> _scenes = new Queue<string>();

        private ViewObjectPool<SkillViewObjectNode> _skillPool;
        private ViewObjectPool<AuraViewObjectNode>  _auraPool;

        public override void _EnterTree()
        {
            if (Pooling)
            {
                SkillsView.Pool = _skillPool = new ViewObjectPool<SkillViewObjectNode>();
                AurasView.Pool  = _auraPool  = new ViewObjectPool<AuraViewObjectNode>();
            }
        }

        public override void _Ready()
        {
            // Not in _EnterTree: in a level that is the main scene, that runs before the autoload of the asset database is ready.
            QuantumAssetDB assets = QuantumAssetDB.Global;

            foreach (AssetGuid guid in FindAssets<SkillConfig>(assets))
            {
                foreach (SkillViewObject viewObject in ((SkillConfig)assets.GetAsset(guid)).ViewObjects ?? Array.Empty<SkillViewObject>())
                {
                    _scenes.Enqueue(viewObject?.Scene);
                }
            }

            foreach (AssetGuid guid in FindAssets<AuraConfig>(assets))
            {
                foreach (AuraViewObject viewObject in ((AuraConfig)assets.GetAsset(guid)).ViewObjects ?? Array.Empty<AuraViewObject>())
                {
                    _scenes.Enqueue(viewObject?.Scene);
                }
            }

            if (EntityViews == false)
                return;

            // The entity view manager loads its own copy of the scene. It is quick then, as the meshes, materials and nested scenes are loaded.
            foreach (AssetGuid guid in FindAssets<EntityView>(assets))
            {
                if (assets.TryGetView(guid, out QuantumViewEntry view))
                {
                    _scenes.Enqueue(view.ScenePath);
                }
            }
        }

        public override void _Process(double delta)
        {
            if (_scenes.TryDequeue(out string path))
            {
                ViewObjectScenes.Preload(path);
            }
            else
            {
                SetProcess(false);
            }
        }

        public override void _ExitTree()
        {
            if (SkillsView.Pool == _skillPool)
            {
                SkillsView.Pool = null;
            }

            if (AurasView.Pool == _auraPool)
            {
                AurasView.Pool = null;
            }

            _skillPool?.Clear();
            _auraPool?.Clear();
            _skillPool = null;
            _auraPool  = null;

            _scenes.Clear();
            ViewObjectScenes.Clear();
        }

        private static List<AssetGuid> FindAssets<T>(QuantumAssetDB assets) where T : AssetObject
        {
            List<AssetGuid>  guids = new List<AssetGuid>();
            AssetObjectQuery query = new AssetObjectQuery(typeof(T));

            while (assets.FindNextAssetGuid(ref query, out AssetGuid guid))
            {
                guids.Add(guid);
            }

            return guids;
        }
    }
}
