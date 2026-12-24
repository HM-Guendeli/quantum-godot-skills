namespace SkillsArena;

using System.Linq;
using Godot;

/// <summary>
/// Lets the player change the skills in a <see cref="SkillsManagementZone"/>: frees the mouse, blurs the world and shows
/// what to do, until the player leaves the zone or presses Done. Main thread.
/// </summary>
public partial class UISkillManagement : Control {
  [Export] public Control EditHint;
  [Export] public BaseButton DoneButton;
  [Export] public UIBlur Blur;
  [Export] public float BlurFadeDuration = 0.2f;

  bool _isDone;

  public bool IsEditing { get; private set; }

  public override void _Ready() {
    DoneButton.Pressed += () => _isDone = true;
  }

  /// <param name="player">The local player's character.</param>
  public void Refresh(Node3D player, bool isAlive, bool isPickerOpen) {
    var zones = GetTree().GetNodesInGroup(SkillsManagementZone.Group).Cast<SkillsManagementZone>().ToList();
    var current = isAlive ? zones.Find(z => z.Contains(player.GlobalPosition)) : null;
    _isDone &= current != null;
    var isEditing = current != null && !_isDone;
    if (isEditing != IsEditing) {
      IsEditing = isEditing;
      Godot.Input.MouseMode = isEditing ? Godot.Input.MouseModeEnum.Visible : Godot.Input.MouseModeEnum.Captured;
    }
    foreach (var zone in zones) {
      zone.Label.Visible = zone != current;
    }
    EditHint.Visible = isEditing && !isPickerOpen;
    Blur.Step(isEditing, BlurFadeDuration, (float)GetProcessDeltaTime());
  }

  /// <summary>Fades the blur out while the HUD is hidden.</summary>
  public void Hide(float deltaTime) {
    IsEditing = false;   // the menu captures the mouse when it closes: Refresh frees it again
    Blur.Step(false, BlurFadeDuration, deltaTime);
  }
}
