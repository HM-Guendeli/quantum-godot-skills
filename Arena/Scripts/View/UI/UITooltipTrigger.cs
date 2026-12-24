namespace SkillsArena;

using Godot;

/// <summary>Shows a tooltip while the mouse is over the parent, a <see cref="Control"/>. Main thread.</summary>
public partial class UITooltipTrigger : Node {
  [Export] public string Title = "";
  [Export(PropertyHint.MultilineText)] public string Body = "";
  [Export] public string Footer = "";

  Control _control;

  /// <summary>Whether the control that has the tooltip is on the screen.</summary>
  public bool IsActive => IsInsideTree() && _control.IsVisibleInTree();

  public override void _Ready() {
    _control = GetParent<Control>();
    _control.MouseEntered += () => UITooltip.Instance?.Show(this);
    _control.MouseExited += Hide;
    _control.VisibilityChanged += () => {
      if (!IsActive) {
        Hide();
      }
    };
  }

  public override void _ExitTree() => Hide();

  void Hide() => UITooltip.Instance?.Hide(this);
}
