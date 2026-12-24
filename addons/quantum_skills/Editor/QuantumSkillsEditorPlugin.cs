#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using Godot;
    using Quantum.Editor;

    /// <summary>
    /// Plugin entry of the Quantum Skills addon: the inspector of skill assets and the projectile gizmo. The view nodes are global classes and work without it.
    /// Needs the Quantum plugin to be enabled.
    /// </summary>
    [Tool]
    public partial class QuantumSkillsEditorPlugin : EditorPlugin, ISerializationListener
    {
        private SkillsInspectorPlugin      _inspectorPlugin;
        private SkillProjectileGizmoPlugin _gizmoPlugin;

        private static QuantumAssetIndexReader _assetIndex;

        public override void _EnterTree()
        {
            _inspectorPlugin = new SkillsInspectorPlugin();
            AddInspectorPlugin(_inspectorPlugin);

            _gizmoPlugin = new SkillProjectileGizmoPlugin();
            AddNode3DGizmoPlugin(_gizmoPlugin);

            // Connected by name, so they can be disconnected after an assembly reload. An edit sends the first signal, undo and redo the second.
            GetUndoRedo().Connect(EditorUndoRedoManager.SignalName.HistoryChanged, new Callable(this, MethodName.OnEdited));
            GetUndoRedo().Connect(EditorUndoRedoManager.SignalName.VersionChanged, new Callable(this, MethodName.OnEdited));

            Initialize();
        }

        public override void _ExitTree()
        {
            GetUndoRedo().Disconnect(EditorUndoRedoManager.SignalName.VersionChanged, new Callable(this, MethodName.OnEdited));
            GetUndoRedo().Disconnect(EditorUndoRedoManager.SignalName.HistoryChanged, new Callable(this, MethodName.OnEdited));

            RemoveNode3DGizmoPlugin(_gizmoPlugin);
            _gizmoPlugin.Dispose();
            _gizmoPlugin = null;

            RemoveInspectorPlugin(_inspectorPlugin);
            _inspectorPlugin = null;

            SkillInspectorRows.Clear();
            Deinitialize();
        }

        public void OnBeforeSerialize()
        {
            Deinitialize();
        }

        public void OnAfterDeserialize()
        {
            // An assembly reload resets static fields.
            Initialize();
        }

        private void OnEdited()
        {
            _inspectorPlugin?.CallDeferred(SkillsInspectorPlugin.MethodName.Refresh);
            _gizmoPlugin?.CallDeferred(SkillProjectileGizmoPlugin.MethodName.Refresh);
        }

        private static void Initialize()
        {
            _assetIndex = new QuantumAssetIndexReader(QuantumAssetIndexReader.ProjectIndexPath);
            SkillModuleUtility.AssetNameProvider = GetAssetName;

            // Descriptions show component names. A game fills this table when it starts, the editor has none.
            if (ComponentTypeId.Type == null)
            {
                Statics.InitComponentTypeId();
            }
        }

        private static void Deinitialize()
        {
            SkillModuleUtility.AssetNameProvider = null;
            _assetIndex?.Dispose();
            _assetIndex = null;
        }

        private static string GetAssetName(AssetGuid guid)
        {
            _assetIndex.Refresh();

            QuantumAssetIndex index = _assetIndex.Index;
            int               i     = index != null ? Array.IndexOf(index.AssetGuids, guid.Value) : -1;

            return i >= 0 ? index.AssetPaths[i].GetFile() : null;
        }
    }
}
#endif
