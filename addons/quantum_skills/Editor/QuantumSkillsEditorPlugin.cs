#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using Godot;
    using Quantum.Editor;

    /// <summary>
    /// Plugin entry of the Quantum Skills addon: the inspector of skill assets, their validation and the projectile gizmo. The view nodes are global classes and work without it.
    /// Needs the Quantum plugin to be enabled.
    /// </summary>
    [Tool]
    public partial class QuantumSkillsEditorPlugin : EditorPlugin, ISerializationListener
    {
        private const string VALIDATE_MENU = "Validate Quantum Skills";

        private SkillsInspectorPlugin      _inspectorPlugin;
        private SkillProjectileGizmoPlugin _gizmoPlugin;

        private static QuantumAssetIndexReader _assetIndex;
        private static SkillValidationDialog   _validationDialog;

        public override void _EnterTree()
        {
            SkillAnimations.AddSetting();

            _inspectorPlugin = new SkillsInspectorPlugin();
            AddInspectorPlugin(_inspectorPlugin);

            _gizmoPlugin = new SkillProjectileGizmoPlugin();
            AddNode3DGizmoPlugin(_gizmoPlugin);

            // Connected by name, so they can be disconnected after an assembly reload. An edit sends the first signal, undo and redo the second.
            GetUndoRedo().Connect(EditorUndoRedoManager.SignalName.HistoryChanged, new Callable(this, MethodName.OnEdited));
            GetUndoRedo().Connect(EditorUndoRedoManager.SignalName.VersionChanged, new Callable(this, MethodName.OnEdited));

            EditorInterface.Singleton.GetResourceFilesystem().Connect(EditorFileSystem.SignalName.FilesystemChanged, new Callable(this, MethodName.OnFilesChanged));
            AddToolMenuItem(VALIDATE_MENU, new Callable(this, MethodName.OnValidate));

            Initialize();
        }

        public override void _ExitTree()
        {
            RemoveToolMenuItem(VALIDATE_MENU);
            EditorInterface.Singleton.GetResourceFilesystem().Disconnect(EditorFileSystem.SignalName.FilesystemChanged, new Callable(this, MethodName.OnFilesChanged));

            if (IsInstanceValid(_validationDialog))
            {
                _validationDialog.QueueFree();
            }
            _validationDialog = null;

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

        /// <summary>
        /// Checks all skill assets and shows the result in a window.
        /// </summary>
        internal static void OpenValidation()
        {
            if (IsInstanceValid(_validationDialog) == false)
            {
                _validationDialog = new SkillValidationDialog();
                EditorInterface.Singleton.GetBaseControl().AddChild(_validationDialog);
            }

            _validationDialog.PopupCentered((Vector2I)(new Vector2(1000, 500) * EditorInterface.Singleton.GetEditorScale()));
            _validationDialog.Validate();
        }

        /// <summary>
        /// Returns the asset index of the project, or null if there is none. Callers keep no reference to it.
        /// </summary>
        internal static QuantumAssetIndex GetAssetIndex()
        {
            _assetIndex.Refresh();
            return _assetIndex.Index;
        }

        private void OnValidate()
        {
            OpenValidation();
        }

        private void OnFilesChanged()
        {
            SkillAnimations.Clear();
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
            QuantumAssetIndex index = GetAssetIndex();
            int               i     = index != null ? Array.IndexOf(index.AssetGuids, guid.Value) : -1;

            return i >= 0 ? index.AssetPaths[i].GetFile() : null;
        }
    }
}
#endif
