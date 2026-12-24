namespace SkillsArena;

using Godot;

/// <summary>A place in the level where the player can change the skills. See <see cref="UISkillManagement"/>. Main thread.</summary>
public partial class SkillsManagementZone : Node3D {
  public const string Group = "SkillsManagementZone";

  [Export] public float Radius = 2.5f;

  /// <summary>Above and below the node.</summary>
  [Export] public float Height = 3;
  [Export] public Node3D Label;

  public override void _EnterTree() {
    AddToGroup(Group);
  }

  public bool Contains(Vector3 position) {
    var offset = position - GlobalPosition;
    return Mathf.Abs(offset.Y) <= Height && new Vector2(offset.X, offset.Z).LengthSquared() <= Radius * Radius;
  }
}
