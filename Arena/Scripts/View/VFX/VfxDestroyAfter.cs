namespace SkillsArena;

using Godot;

/// <summary>Frees the effect after a time. Unity's <c>DestroyAfter</c>.</summary>
[GlobalClass]
public partial class VfxDestroyAfter : VfxBehaviour {
  [Export] public float Time;

  protected override void OnUpdate(float deltaTime) {
    Time -= deltaTime;
    if (Time <= 0) {
      Target.QueueFree();
    }
  }
}
