namespace SkillsArena;

using Godot;

/// <summary>A character in the menu. Main thread.</summary>
public partial class MenuCharacter : Starter.UIButton {
  /// <summary>The GUID of the character's entity prototype.</summary>
  [Export] public long Prototype;
  [Export] public TextureRect Avatar;
  [Export] public CanvasItem Glow;
  [Export] public Color DimColor = new(0.55f, 0.55f, 0.6f);
  [Export] public float PulseSpeed = 2.5f;

  public void SetSelected(bool isSelected) {
    Avatar.SelfModulate = isSelected ? Colors.White : DimColor;
    Glow.Visible = isSelected;
  }

  public override void _Process(double delta) {
    base._Process(delta);
    Glow.SelfModulate = Glow.SelfModulate with { A = 0.75f + 0.25f * Mathf.Sin(Time.GetTicksMsec() / 1000f * PulseSpeed) };
  }
}
