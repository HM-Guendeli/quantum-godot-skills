namespace SkillsArena;

using Godot;

/// <summary>A button that changes its picture while the mouse is over it or presses it. Main thread.</summary>
public partial class UISpriteButton : Button {
  [Export] public UISliced Target;
  [Export] public Texture2D Highlighted;
  [Export] public Texture2D PressedDown;

  Texture2D _normal;

  public override void _Ready() {
    _normal = Target.Texture;
  }

  public override void _Process(double delta) {
    Target.Texture = GetDrawMode() switch {
      DrawMode.Hover => Highlighted,
      DrawMode.Pressed or DrawMode.HoverPressed => PressedDown,
      _ => _normal,
    };
  }
}
