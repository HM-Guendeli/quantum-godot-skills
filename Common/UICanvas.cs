namespace Starter {
  using Godot;

  /// <summary>
  /// The root of a UI laid out for 1920×1080, scaled to the window as the Unity sample's canvas scaler does it ("Scale
  /// With Screen Size", match width and height half and half: the geometric mean of the two ratios). Its size is the
  /// window in layout units, so its children's anchors place them as Unity's do. Main thread.
  /// </summary>
  public partial class UICanvas : Control {
    /// <summary>The resolution the UI is laid out for (the sample's <c>ReferenceResolution</c>).</summary>
    public static readonly Vector2 ReferenceResolution = new(1920, 1080);

    public override void _EnterTree() {
      GetViewport().SizeChanged += FitToWindow;
      FitToWindow();
    }

    public override void _ExitTree() {
      GetViewport().SizeChanged -= FitToWindow;
    }

    void FitToWindow() {
      var window = GetViewport().GetVisibleRect().Size;
      var scale = Mathf.Sqrt(window.X / ReferenceResolution.X * (window.Y / ReferenceResolution.Y));
      Scale = new Vector2(scale, scale);
      Size = window / scale;
    }
  }
}
