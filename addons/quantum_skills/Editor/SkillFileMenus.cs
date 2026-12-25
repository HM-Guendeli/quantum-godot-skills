#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using Godot;

    /// <summary>
    /// "Create New → Quantum Skill..." in the context menu of the FileSystem dock.
    /// </summary>
    [Tool]
    public partial class SkillCreateMenu : EditorContextMenuPlugin
    {
        public override void _PopupMenu(string[] paths)
        {
            AddContextMenuItem("Quantum Skill...", new Callable(this, MethodName.OnPressed));
        }

        private void OnPressed(string[] paths)
        {
            QuantumSkillsEditorPlugin.OpenCreateSkill(paths.Length > 0 ? paths[0] : "res://");
        }
    }

    /// <summary>
    /// "Find Skill Usages" in the context menu of a file in the FileSystem dock.
    /// </summary>
    [Tool]
    public partial class SkillUsagesMenu : EditorContextMenuPlugin
    {
        public override void _PopupMenu(string[] paths)
        {
            if (paths.Length == 1 && paths[0].EndsWith('/') == false)
            {
                AddContextMenuItem("Find Skill Usages", new Callable(this, MethodName.OnPressed));
            }
        }

        private void OnPressed(string[] paths)
        {
            QuantumSkillsEditorPlugin.OpenUsages(paths[0]);
        }
    }
}
#endif
