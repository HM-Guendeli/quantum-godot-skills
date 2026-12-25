#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System.Collections.Generic;
    using Godot;

    /// <summary>
    /// Window that asks for the name and the starting point of a new skill.
    /// </summary>
    [Tool]
    public partial class SkillCreateDialog : ConfirmationDialog
    {
        private readonly LineEdit     _name     = new LineEdit { PlaceholderText = "Ice Storm", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        private readonly OptionButton _template = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        private readonly Label        _status   = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsVertical = Control.SizeFlags.ExpandFill };

        private List<SkillTemplates.Template> _templates = new List<SkillTemplates.Template>();
        private string                        _parent    = "res://";

        /// <summary>Godot creates editor scripts through this constructor, for example after an assembly reload.</summary>
        public SkillCreateDialog()
        {
            Title        = "New Quantum Skill";
            OkButtonText = "Create";

            GridContainer grid = new GridContainer { Columns = 2 };
            grid.AddChild(new Label { Text = "Name" });
            grid.AddChild(_name);
            grid.AddChild(new Label { Text = "Start from" });
            grid.AddChild(_template);

            VBoxContainer box = new VBoxContainer();
            box.AddChild(grid);
            box.AddChild(_status);
            AddChild(box);
            RegisterTextEnter(_name);

            _name.TextChanged      += _ => Refresh();
            _template.ItemSelected += _ => Refresh();
            Confirmed              += OnConfirmed;
        }

        /// <summary>
        /// Opens the window for a skill in a folder.
        /// </summary>
        public void Open(string parent)
        {
            _parent    = parent;
            _templates = SkillTemplates.GetTemplates();

            _template.Clear();
            _template.AddItem("Empty skill");
            foreach (SkillTemplates.Template template in _templates)
            {
                _template.AddItem($"Copy of {template.Name}");
                _template.SetItemTooltip(_template.ItemCount - 1, template.Folder);
            }

            _name.Text = "";
            Refresh();
            PopupCentered((Vector2I)(new Vector2(480, 190) * EditorInterface.Singleton.GetEditorScale()));
            _name.GrabFocus();
        }

        private void Refresh()
        {
            string error = SkillTemplates.GetError(_parent, _name.Text);

            GetOkButton().Disabled = error != null;
            _status.Text = error ?? $"Creates {SkillTemplates.GetFolder(_parent, _name.Text)}/" + (_templates.Count == 0 ? $"\nList skill folders to start from in the project setting {SkillTemplates.SETTING}." : "");
        }

        private void OnConfirmed()
        {
            int index = _template.Selected - 1;
            QuantumSkillsEditorPlugin.CreateSkill(_parent, _name.Text.Trim(), index >= 0 && index < _templates.Count ? _templates[index] : null);
        }
    }
}
#endif
