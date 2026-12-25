namespace SkillsArena;

using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// What the views of the Arena share: the player's input, aiming and camera, and the character of the local player.
/// <c>Arena/Prefabs/ArenaPlayer.tscn</c> has one with the nodes it refers to; a level contains one instance of it.
/// Main thread.
/// </summary>
public partial class ViewContext : Node {
  const string Group = "ArenaViewContext";

  [Export] public PlayerInput PlayerInput;
  [Export] public PlayerAiming PlayerAiming;
  [Export] public PlayerCamera PlayerCamera;

  /// <summary>The view of the local player's character, null while there is none. The first one, if several play on this machine.</summary>
  public PlayerView LocalPlayerView { get; private set; }

  /// <summary>The local player, <see cref="PlayerRef.None"/> while there is no character.</summary>
  public PlayerRef LocalPlayer { get; private set; }

  public EntityRef LocalPlayerEntity => LocalPlayerView != null ? LocalPlayerView.EntityRef : EntityRef.None;
  public Node3D LocalPlayerTransform => LocalPlayerView?.Root;
  public SkillsView LocalPlayerSkills => LocalPlayerView?.Skills;
  public AurasView LocalPlayerAuras => LocalPlayerView?.Auras;
  public QuantumGame Game => LocalPlayerView?.Game;
  public Frame PredictedFrame => LocalPlayerView?.PredictedFrame;

  /// <summary>The context of the level that <paramref name="node"/> is in, or null.</summary>
  public static ViewContext Find(Node node) => node.GetTree().GetFirstNodeInGroup(Group) as ViewContext;

  public override void _EnterTree() {
    AddToGroup(Group);
  }

  public override void _ExitTree() {
    VfxBehaviour.Pool.Clear();
  }

  internal void SetLocalPlayer(PlayerView view, PlayerRef player) {
    LocalPlayerView = view;
    LocalPlayer = player;
    PlayerInput?.Reset();
  }

  internal void ClearLocalPlayer(PlayerView view) {
    if (LocalPlayerView != view) {
      return;
    }
    PlayerAiming?.Cancel();
    LocalPlayerView = null;
    LocalPlayer = PlayerRef.None;
  }
}
