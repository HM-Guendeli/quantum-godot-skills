#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Linq;
    using Godot;
    using Quantum.Editor;

    /// <summary>
    /// Plugin entry of the Quantum Skills addon: the inspector of skill assets, their validation, the search for usages, the creation of skills and the projectile gizmo. The view nodes are global classes and work without it.
    /// Needs the Quantum plugin to be enabled.
    /// </summary>
    [Tool]
    public partial class QuantumSkillsEditorPlugin : EditorPlugin, ISerializationListener
    {
        private const string VALIDATE_MENU  = "Validate Quantum Skills";
        private const double RETRY_DELAY    = 0.1;
        private const ulong  CREATE_TIMEOUT = 60000;

        private SkillsInspectorPlugin      _inspectorPlugin;
        private SkillProjectileGizmoPlugin _gizmoPlugin;
        private SkillCreateMenu            _createMenu;
        private SkillUsagesMenu            _usagesMenu;

        private static QuantumAssetIndexReader _assetIndex;
        private static SkillValidationDialog   _validationDialog;
        private static SkillUsagesDialog       _usagesDialog;
        private static SkillCreateDialog       _createDialog;

        // A new skill, until the editor has imported it.
        private static string _createdSkill;
        private static ulong  _createdSkillTimeout;

        public override void _EnterTree()
        {
            SkillAnimations.AddSetting();
            SkillTemplates.AddSetting();

            _inspectorPlugin = new SkillsInspectorPlugin();
            AddInspectorPlugin(_inspectorPlugin);

            _gizmoPlugin = new SkillProjectileGizmoPlugin();
            AddNode3DGizmoPlugin(_gizmoPlugin);

            _createMenu = new SkillCreateMenu();
            AddContextMenuPlugin(EditorContextMenuPlugin.ContextMenuSlot.FilesystemCreate, _createMenu);

            _usagesMenu = new SkillUsagesMenu();
            AddContextMenuPlugin(EditorContextMenuPlugin.ContextMenuSlot.Filesystem, _usagesMenu);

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

            CloseDialog(ref _validationDialog);
            CloseDialog(ref _usagesDialog);
            CloseDialog(ref _createDialog);

            RemoveContextMenuPlugin(_createMenu);
            _createMenu = null;

            RemoveContextMenuPlugin(_usagesMenu);
            _usagesMenu = null;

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
            OpenDialog(ref _validationDialog);
            _validationDialog.PopupCentered((Vector2I)(new Vector2(1000, 500) * EditorInterface.Singleton.GetEditorScale()));
            _validationDialog.Validate();
        }

        /// <summary>
        /// Finds the files that use a file and shows them in a window.
        /// </summary>
        internal static void OpenUsages(string path)
        {
            OpenDialog(ref _usagesDialog);
            _usagesDialog.PopupCentered((Vector2I)(new Vector2(900, 500) * EditorInterface.Singleton.GetEditorScale()));
            _usagesDialog.Search(ResourceUid.EnsurePath(path));
        }

        /// <summary>
        /// Opens the window for a new skill.
        /// </summary>
        internal static void OpenCreateSkill(string folder)
        {
            OpenDialog(ref _createDialog);
            _createDialog.Open(folder);
        }

        /// <summary>
        /// Creates a skill. It opens once the editor has imported its files and its entities are baked.
        /// </summary>
        internal static void CreateSkill(string folder, string displayName, SkillTemplates.Template template)
        {
            _createdSkill        = SkillTemplates.Create(folder, displayName, template);
            _createdSkillTimeout = Time.GetTicksMsec() + CREATE_TIMEOUT;

            FinishCreatedSkill();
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

        private static void FinishCreatedSkill()
        {
            if (_createdSkill == null)
                return;

            string           skill      = _createdSkill;
            EditorFileSystem fileSystem = EditorInterface.Singleton.GetResourceFilesystem();

            // The import can still run after the scan: Godot shows its progress in between, which also runs timers.
            bool                      isBusy    = fileSystem.IsScanning() || fileSystem.IsImporting();
            EditorFileSystemDirectory directory = isBusy ? null : fileSystem.GetFilesystemPath(skill.GetBaseDir());
            bool                      isListed  = directory != null && directory.FindFileIndex(skill.GetFile()) >= 0;

            if (isListed == false || SkillTemplates.IsImported(skill.GetBaseDir()) == false)
            {
                if (Time.GetTicksMsec() > _createdSkillTimeout)
                {
                    _createdSkill = null;
                    GD.PushWarning($"Quantum Skills: the editor did not import {skill.GetBaseDir()} in time. Open the skill once it has, and bake its scenes.");
                    return;
                }

                // Godot ignores a scan that is requested right after another one, so this repeats until the files are listed.
                if (isBusy == false && isListed == false)
                {
                    fileSystem.Scan();
                }

                EditorInterface.Singleton.GetBaseControl().GetTree().CreateTimer(RETRY_DELAY).Timeout += FinishCreatedSkill;
                return;
            }

            _createdSkill = null;

            // Bakes the projectiles, zones and other entities, and adds all new assets to the index.
            string[] scenes = Enumerable.Range(0, directory.GetFileCount()).Select(directory.GetFilePath).Where(path => path.EndsWith(".tscn", StringComparison.Ordinal)).ToArray();
            QuantumEditorPlugin.BakeProjectScenes(scenes, all: false, reportSummary: false);

            EditorInterface.Singleton.SelectFile(skill);
            EditorInterface.Singleton.EditResource(ResourceLoader.Load(skill));
        }

        private static void OpenDialog<T>(ref T dialog) where T : Window, new()
        {
            if (IsInstanceValid(dialog) == false)
            {
                dialog = new T();
                EditorInterface.Singleton.GetBaseControl().AddChild(dialog);
            }
        }

        private static void CloseDialog<T>(ref T dialog) where T : Window
        {
            if (IsInstanceValid(dialog))
            {
                dialog.QueueFree();
            }

            dialog = null;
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
