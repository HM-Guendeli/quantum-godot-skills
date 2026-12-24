namespace SkillsArena;

using Godot;

/// <summary>The point of a character or dummy that effects aim at.</summary>
[GlobalClass]
public partial class VfxAimTarget : Marker3D {
  public const string Group = "ArenaAimTarget";

  public override void _EnterTree() {
    AddToGroup(Group);
  }
}
