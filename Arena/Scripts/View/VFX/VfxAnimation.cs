namespace SkillsArena;

using Godot;

/// <summary>
/// Plays the only clip of an effect from its start whenever the effect becomes visible. A clip may animate materials,
/// so each mesh it animates gets a material of its own. Main thread.
/// </summary>
[GlobalClass]
public partial class VfxAnimation : AnimationPlayer {
  [Export] public StringName Clip;

  Node3D _target;

  public override void _Ready() {
    _target = GetParent<Node3D>();
    var animation = GetAnimation(Clip);
    var root = GetNode(RootNode);
    for (int i = 0, count = animation.GetTrackCount(); i < count; ++i) {
      var path = animation.TrackGetPath(i);
      if (path.GetSubNameCount() > 1 && path.GetSubName(0) == "material_override"
          && root.GetNode(path.GetConcatenatedNames().ToString()) is GeometryInstance3D { MaterialOverride: { } material } mesh
          && !mesh.HasMeta("OwnMaterial")) {
        mesh.MaterialOverride = (Material)material.Duplicate();
        mesh.SetMeta("OwnMaterial", true);
      }
    }
    Connect();
  }

  public override void _EnterTree() {
    if (IsNodeReady()) {
      Connect();   // again, from a pool
    }
  }

  public override void _ExitTree() {
    _target.VisibilityChanged -= Restart;
  }

  void Connect() {
    _target.VisibilityChanged += Restart;
    Restart();
  }

  void Restart() {
    Stop(true);
    if (_target.IsVisibleInTree()) {
      Play(Clip);
      Advance(0);   // the first frame already shows the clip
    }
  }
}
