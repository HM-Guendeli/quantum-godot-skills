namespace SkillsArena;

using Godot;

/// <summary>The fill of a bar: its right side moves, so its rounded end stays whole. Main thread.</summary>
[Tool]
public partial class UIFillBar : UISliced {
  float? _fullRight;

  public void SetProgress(float progress) {
    _fullRight ??= OffsetRight;
    var width = GetParentAreaSize().X * (AnchorRight - AnchorLeft) - OffsetLeft + _fullRight.Value;
    OffsetRight = _fullRight.Value - width * (1 - Mathf.Clamp(progress, 0, 1));
  }
}
