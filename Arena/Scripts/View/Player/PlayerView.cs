namespace SkillsArena;

using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// The view of an Arena character. The view of the local player registers itself in the <see cref="ViewContext"/> and
/// moves the camera after the character moved. The nodes next to it do the rest: <see cref="PlayerAnimator"/>,
/// <see cref="PlayerLights"/>, <see cref="SkillsView"/> and <see cref="AurasView"/>. Main thread.
/// </summary>
public partial class PlayerView : QuantumEntityView {
  [Export] public SkillsView Skills;
  [Export] public AurasView Auras;

  /// <summary>The character's model. The camera fades its meshes when it gets close.</summary>
  [Export] public Node3D Model;

  /// <summary>The portrait in the HUD.</summary>
  [Export] public Texture2D Avatar;

  ViewContext _context;

  /// <summary>The node that the entity moves.</summary>
  public Node3D Root { get; private set; }

  protected override void OnActivate(Frame frame) {
    Root = GetNode<Node3D>(Target);
    var player = frame.Get<PlayerData>(EntityRef).Player;
    var context = ViewContext.Find(this);
    if (context == null || !Game.PlayerIsLocal(player) || context.LocalPlayerView != null) {
      return;
    }
    _context = context;
    _context.SetLocalPlayer(this, player);
  }

  protected override void OnUpdateView() {
    _context?.PlayerCamera?.UpdateView();
  }

  protected override void OnDeactivate() {
    if (_context != null && IsInstanceValid(_context)) {
      _context.ClearLocalPlayer(this);
    }
    _context = null;
  }
}
