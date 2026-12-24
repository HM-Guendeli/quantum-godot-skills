namespace SkillsArena;

using Godot;
using Quantum;

/// <summary>A group of skills in the <see cref="UISkillPicker"/>.</summary>
[Tool, GlobalClass]
public partial class UISkillCategory : Resource {
  [Export] public string Name = "";
  [Export] public Godot.Collections.Array<QuantumAsset> Skills = new();
}
