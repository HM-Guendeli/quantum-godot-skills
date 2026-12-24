namespace SkillsArena;

using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>Moves the effect of an aimed skill, a child of whose root it is, to the position the player aimed at.</summary>
[GlobalClass]
public partial class VfxAimPoint : Node {
  public override void _Ready() {
    var root = GetParent<SkillViewObjectNode>();
    root.Initialized += () => MoveToAim(root);
  }

  static unsafe void MoveToAim(SkillViewObjectNode root) {
    var frame = root.Game?.Frames.Predicted;
    if (frame == null || !Skill.TryGetSkillData(frame, root.Skill, out SkillAim* aim)) {
      return;
    }
    root.GlobalPosition = GodotSpace.ToGodot(aim->Position);
  }
}
