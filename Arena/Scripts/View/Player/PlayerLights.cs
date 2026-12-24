namespace SkillsArena;

using Godot;
using Quantum;

/// <summary>
/// Two lights that shine only on the characters of this kind: the key light stays on the camera's side, the tint light
/// behind the character. Main thread.
/// </summary>
public partial class PlayerLights : Node, IEntityViewListener {
  [Export] public OmniLight3D Key;
  [Export] public OmniLight3D Tint;

  /// <summary>The model that the lights shine on.</summary>
  [Export] public Node3D Model;

  /// <summary>The render layer of the lights, added to the layers of the model's meshes.</summary>
  [Export(PropertyHint.Layers3DRender)] public uint LightLayer = 2;

  [Export] public float Height = 1.1f;

  /// <summary>x: to the right of the screen, y: up, z: towards the camera.</summary>
  [Export] public Vector3 KeyOffset = new(-1.0f, 0.8f, 1.8f);
  [Export] public Vector3 TintOffset = new(1.6f, 1.0f, -1.6f);

  Node3D _root;

  public override void _Ready() {
    Key.LightCullMask = LightLayer;
    Tint.LightCullMask = LightLayer;
    foreach (var node in Model.FindChildren("*", nameof(VisualInstance3D), owned: false)) {
      ((VisualInstance3D)node).Layers |= LightLayer;
    }
  }

  public void OnActivate(QuantumEntityView view, Frame frame) {
    _root = view.GetNode<Node3D>(view.Target);
  }

  public void OnUpdateView(QuantumEntityView view) {
    var focus = _root.GlobalPosition + Vector3.Up * Height;
    Tint.GlobalPosition = focus + TintOffset;
    if (GetViewport().GetCamera3D() is not { } camera) {
      return;
    }
    var toward = camera.GlobalBasis.Z.Slide(Vector3.Up).Normalized();
    Key.GlobalPosition = focus + camera.GlobalBasis.X * KeyOffset.X + Vector3.Up * KeyOffset.Y + toward * KeyOffset.Z;
  }

  public void OnDeactivate(QuantumEntityView view) {
  }

  public void OnGameChanged(QuantumEntityView view) {
  }
}
