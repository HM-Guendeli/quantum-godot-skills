namespace SkillsArena;

using Godot;

/// <summary>The tooltip next to the mouse. A <see cref="UITooltipTrigger"/> shows it. Main thread.</summary>
public partial class UITooltip : CanvasLayer {
  public static UITooltip Instance { get; private set; }

  [Export] public Control Panel;
  [Export] public Label Title;
  [Export] public Label Body;
  [Export] public Label Footer;
  [Export] public float PaddingLeft = 14;
  [Export] public float PaddingRight = 14;
  [Export] public float PaddingTop = 10;
  [Export] public float PaddingBottom = 12;
  [Export] public float Spacing = 5;

  /// <summary>From the mouse; y points up.</summary>
  [Export] public Vector2 Offset = new(9, 7);

  /// <summary>The distance to the border of the window.</summary>
  [Export] public float Margin = 12;

  /// <summary>Per second.</summary>
  [Export] public float FadeSpeed = 12;

  UITooltipTrigger _trigger;
  float _alpha;

  /// <summary>Whether a control under the mouse has a tooltip.</summary>
  public bool IsShown => _trigger is { IsActive: true } && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Visible;

  public override void _EnterTree() {
    Instance = this;
  }

  public override void _Ready() {
    Panel.Modulate = Colors.Transparent;
  }

  public override void _ExitTree() {
    if (Instance == this) {
      Instance = null;
    }
  }

  public void Show(UITooltipTrigger trigger) {
    _trigger = trigger;
    Title.Text = trigger.Title;
    Body.Text = trigger.Body;
    Footer.Text = trigger.Footer;
    Layout();
    Place();
  }

  public void Hide(UITooltipTrigger trigger) {
    if (_trigger == trigger) {
      _trigger = null;
    }
  }

  public override void _Process(double delta) {
    var isShown = IsShown;
    _alpha = Mathf.MoveToward(_alpha, isShown ? 1 : 0, FadeSpeed * (float)delta);
    Panel.Modulate = new Color(1, 1, 1, _alpha);
    if (isShown) {
      Place();
    }
  }

  void Layout() {
    var width = Panel.Size.X - PaddingLeft - PaddingRight;
    var top = PaddingTop;
    foreach (var label in new[] { Title, Body, Footer }) {
      label.Visible = label.Text.Length > 0;
      if (!label.Visible) {
        continue;
      }
      var height = label.GetThemeFont("font").GetMultilineStringSize(label.Text, HorizontalAlignment.Left, width, label.GetThemeFontSize("font_size")).Y;
      label.Position = new Vector2(PaddingLeft, top);
      label.Size = new Vector2(width, height);
      top += height + Spacing;
    }
    Panel.Size = new Vector2(Panel.Size.X, top - Spacing + PaddingBottom);
  }

  /// <summary>To the upper right of the mouse, or on the other side if there is no room.</summary>
  void Place() {
    var canvas = Panel.GetParent<Control>();
    var mouse = canvas.GetLocalMousePosition();
    var size = Panel.Size;
    var x = mouse.X + Offset.X + size.X <= canvas.Size.X - Margin ? mouse.X + Offset.X : mouse.X - Offset.X - size.X;
    var y = mouse.Y - Offset.Y - size.Y >= Margin ? mouse.Y - Offset.Y - size.Y : mouse.Y + Offset.Y;
    Panel.Position = new Vector2(
      Mathf.Clamp(x, Margin, Mathf.Max(Margin, canvas.Size.X - Margin - size.X)),
      Mathf.Clamp(y, Margin, Mathf.Max(Margin, canvas.Size.Y - Margin - size.Y)));
  }
}
