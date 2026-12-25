#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System.Collections.Generic;
    using System.Linq;
    using Godot;

    /// <summary>
    /// Window with the problems that <see cref="SkillValidator"/> finds. A double click opens the asset. It stays open while the assets are edited.
    /// </summary>
    [Tool]
    public partial class SkillValidationDialog : AcceptDialog
    {
        private readonly Label _summary = new Label();
        private readonly Tree  _tree    = new Tree { HideRoot = true, Columns = 2, SizeFlagsVertical = Control.SizeFlags.ExpandFill, SelectMode = Tree.SelectModeEnum.Row };

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillValidationDialog()
        {
            Title        = "Validate Skills";
            OkButtonText = "Close";
            Exclusive    = false;

            VBoxContainer box = new VBoxContainer();
            box.AddChild(_summary);
            box.AddChild(_tree);
            AddChild(box);
            AddButton("Validate Again", false, "validate");

            _tree.SetColumnExpandRatio(1, 3);
            _tree.ItemActivated += OnItemActivated;
            CustomAction        += _ => Validate();
        }

        /// <summary>
        /// Checks all assets and shows the result.
        /// </summary>
        public void Validate()
        {
            _tree.Clear();

            QuantumAssetIndex index = QuantumSkillsEditorPlugin.GetAssetIndex();
            if (index == null)
            {
                _summary.Text = "The project has no asset index. Build the project first.";
                return;
            }

            List<SkillValidator.Problem> problems = SkillValidator.Validate(index, out int assetCount);

            int errors   = problems.Count(problem => problem.IsError);
            int warnings = problems.Count - errors;
            _summary.Text = problems.Count == 0 ? $"✓ {assetCount} assets checked, no problems." : $"{assetCount} assets checked: {errors} errors, {warnings} warnings. Double-click to open the asset.";

            TreeItem root = _tree.CreateItem();
            foreach (IGrouping<string, SkillValidator.Problem> asset in problems.GroupBy(problem => problem.AssetPath))
            {
                TreeItem header = _tree.CreateItem(root);
                header.SetText(0, asset.Key.GetFile().GetBaseName());
                header.SetTooltipText(0, asset.Key);
                header.SetMetadata(0, asset.Key);

                foreach (SkillValidator.Problem problem in asset)
                {
                    TreeItem item = _tree.CreateItem(header);
                    item.SetText(0, problem.Property);
                    item.SetText(1, problem.Message);
                    item.SetTooltipText(1, problem.Message);
                    item.SetIcon(1, GetThemeIcon(problem.IsError ? "StatusError" : "StatusWarning", "EditorIcons"));
                    item.SetMetadata(0, asset.Key);
                }
            }
        }

        private void OnItemActivated()
        {
            string path = _tree.GetSelected()?.GetMetadata(0).AsString();

            if (string.IsNullOrEmpty(path) == false && ResourceLoader.Exists(path))
            {
                EditorInterface.Singleton.SelectFile(path);
                EditorInterface.Singleton.EditResource(ResourceLoader.Load(path));
            }
        }
    }
}
#endif
