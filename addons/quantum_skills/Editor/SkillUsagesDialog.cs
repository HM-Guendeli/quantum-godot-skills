#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Godot;

    /// <summary>
    /// Window with the files that use a file, and the files that use those, up to the skills. A double click opens a file.
    /// </summary>
    [Tool]
    public partial class SkillUsagesDialog : AcceptDialog
    {
        private readonly Label _summary = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        private readonly Tree  _tree    = new Tree { HideRoot = true, Columns = 2, SizeFlagsVertical = Control.SizeFlags.ExpandFill, SelectMode = Tree.SelectModeEnum.Row };

        private string _path = "";

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillUsagesDialog()
        {
            Title        = "Find Usages";
            OkButtonText = "Close";
            Exclusive    = false;

            VBoxContainer box = new VBoxContainer();
            box.AddChild(_summary);
            box.AddChild(_tree);
            AddChild(box);
            AddButton("Search Again", false, "search");

            _tree.ItemActivated += OnItemActivated;
            CustomAction        += _ => Search(_path);
        }

        /// <summary>
        /// Finds the usages of a file and shows them.
        /// </summary>
        public void Search(string path)
        {
            _path = path;
            _tree.Clear();

            Title = $"Usages of {path.GetFile()}";

            SkillReferences                      references = SkillReferences.Read();
            IReadOnlyList<SkillReferences.Usage> usages     = references.GetUsages(path);
            List<string>                         skills     = references.GetSkills(path);

            string files      = usages.Count == 1 ? "1 file uses it" : $"{usages.Count} files use it";
            string skillNames = skills.Count == 0 ? $"No {(references.IsSkill(path) ? "other " : "")}skill uses it." : $"Skills: {string.Join(", ", skills.Select(skill => skill.GetFile().GetBaseName()))}.";
            _summary.Text = usages.Count == 0 ? "No saved file uses it." : $"{files} directly. {skillNames} Double-click to open a file.";

            HashSet<string> expanded = new HashSet<string>(StringComparer.Ordinal) { path };
            AddItems(references, _tree.CreateItem(), usages, expanded, true);
        }

        private void AddItems(SkillReferences references, TreeItem parent, IEnumerable<SkillReferences.Usage> usages, HashSet<string> expanded, bool isDirect)
        {
            foreach (SkillReferences.Usage usage in usages)
            {
                string   properties = string.Join(", ", usage.Properties);
                TreeItem item       = _tree.CreateItem(parent);

                item.SetText(0, usage.Path.GetFile());
                item.SetTooltipText(0, usage.Path);
                item.SetIcon(0, GetThemeIcon(GetIcon(references, usage.Path), "EditorIcons"));
                item.SetText(1, properties);
                item.SetTooltipText(1, properties);
                item.SetMetadata(0, usage.Path);

                // Each file lists its usages once, so files that use each other end.
                if (expanded.Add(usage.Path))
                {
                    AddItems(references, item, references.GetIndirectUsages(usage.Path), expanded, false);
                }

                item.Collapsed = isDirect == false;
            }
        }

        private static string GetIcon(SkillReferences references, string path)
        {
            if (references.IsSkill(path))
                return "Favorites";

            return path.GetExtension() switch
            {
                "tscn" => "PackedScene",
                "cs"   => "Script",
                "tres" => "Object",
                _      => "File",
            };
        }

        private void OnItemActivated()
        {
            string path = _tree.GetSelected()?.GetMetadata(0).AsString();

            if (string.IsNullOrEmpty(path) || ResourceLoader.Exists(path) == false)
                return;

            EditorInterface.Singleton.SelectFile(path);

            if (path.GetExtension() == "tscn")
            {
                EditorInterface.Singleton.OpenSceneFromPath(path);
            }
            else
            {
                EditorInterface.Singleton.EditResource(ResourceLoader.Load(path));
            }
        }
    }
}
#endif
