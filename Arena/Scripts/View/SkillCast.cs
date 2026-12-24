namespace SkillsArena;

using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>The skill that an entity winds up or channels (<c>EntityUI.TryGetCast</c> in Unity).</summary>
public readonly unsafe struct SkillCast {
  public readonly SkillRef Skill;
  public readonly SkillConfig Config;

  /// <summary>0 to 1 while winding up, 1 to 0 while channeling.</summary>
  public readonly float Progress;

  /// <summary>Seconds, -1 if the skill has no end.</summary>
  public readonly float Remaining;

  SkillCast(SkillRef skill, SkillConfig config, float progress, float remaining) {
    Skill = skill;
    Config = config;
    Progress = progress;
    Remaining = remaining;
  }

  public static bool TryGet(Frame frame, EntityRef entity, out SkillCast cast) {
    cast = default;
    if (!frame.Unsafe.TryGetPointer(entity, out Skills* skills)) {
      return false;
    }
    var active = frame.ResolveList(skills->Active);
    for (var i = 0; i < active.Count; ++i) {
      var skill = active.GetPointer(i);
      var config = frame.FindAsset<SkillConfig>(skill->Config);
      if (config == null) {
        continue;
      }
      var isWindUp = skill->State == ESkillState.Activating && skill->StateDuration > 0;
      var isChannel = skill->State == ESkillState.Active && !string.IsNullOrEmpty(config.ActiveAnimation);
      if (!isWindUp && !isChannel) {
        continue;
      }
      var hasEnd = skill->StateDuration > 0;
      var progress = hasEnd ? skill->StateProgress.AsFloat : 0;
      var remaining = hasEnd ? Mathf.Max(0, (skill->StateDuration - skill->StateTime).AsFloat) : -1;
      cast = new SkillCast(skill->Reference, config, isChannel ? 1 - progress : progress, remaining);
      return true;
    }
    return false;
  }
}
