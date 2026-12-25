#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using Godot;

    /// <summary>
    /// Inspector row of a string field with a <see cref="ResourcePathAttribute"/>: Godot's resource picker, which stores the "uid://" of the file, so the file can be moved.
    /// </summary>
    [Tool]
    public partial class SkillResourcePathProperty : EditorProperty
    {
        private readonly EditorResourcePicker _picker  = new EditorResourcePicker { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        private readonly Label                _missing = new Label { Visible = false, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Stop };

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillResourcePathProperty()
        {
            VBoxContainer box = new VBoxContainer();
            box.AddChild(_picker);
            box.AddChild(_missing);
            AddChild(box);
            AddFocusable(_picker);

            _picker.ResourceChanged  += OnResourceChanged;
            _picker.ResourceSelected += OnResourceSelected;
        }

        internal SkillResourcePathProperty(string type) : this()
        {
            _picker.BaseType = type;
        }

        public override void _UpdateProperty()
        {
            string   path     = GetEditedObject().Get(GetEditedProperty()).AsString();
            Resource resource = Load(path, _picker.BaseType);

            _picker.EditedResource = resource;
            _picker.TooltipText    = resource != null ? resource.ResourcePath : path;
            _missing.Visible       = resource == null && path.Length > 0;
            _missing.Text          = "⚠ Not found: " + path.GetFile();
            _missing.TooltipText   = $"Not a {_picker.BaseType}, or the file does not exist: {path}";
        }

        public override void _SetReadOnly(bool readOnly)
        {
            _picker.Editable = readOnly == false;
        }

        /// <summary>
        /// Loads the resource of a path. Returns null if the path is empty, or not a resource of the type.
        /// </summary>
        internal static Resource Load(string path, string type)
        {
            // An unknown "uid://" logs an error in Godot, even in Exists().
            if (string.IsNullOrEmpty(path) || (path.StartsWith("uid://") && ResourceUid.HasId(ResourceUid.TextToId(path)) == false) || ResourceLoader.Exists(path) == false)
                return null;

            Resource resource = ResourceLoader.Load(path);
            return resource != null && resource.IsClass(type) ? resource : null;
        }

        private void OnResourceChanged(Resource resource)
        {
            string path = resource?.ResourcePath ?? "";

            // A resource that is made here, or that is inside a scene, has no file of its own.
            if (resource != null && (path.Length == 0 || path.Contains("::")))
            {
                GD.PushWarning($"Quantum Skills: {GetEditedProperty()} needs a resource that is saved in a file.");
                _UpdateProperty();
                return;
            }

            EmitChanged(GetEditedProperty(), ResourceUid.PathToUid(path));
        }

        private void OnResourceSelected(Resource resource, bool inspect)
        {
            if (resource != null)
            {
                EditorInterface.Singleton.SelectFile(resource.ResourcePath);
            }
        }
    }
}
#endif
