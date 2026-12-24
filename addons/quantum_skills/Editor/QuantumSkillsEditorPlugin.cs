#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using Godot;

    /// <summary>
    /// Plugin entry of the Quantum Skills addon. The view nodes are global classes and work without it; it is the place for the inspector tooling.
    /// </summary>
    [Tool]
    public partial class QuantumSkillsEditorPlugin : EditorPlugin
    {
    }
}
#endif
