namespace SkillsArena;

using Godot;
using Quantum.Addons.Skills;

/// <summary>Ends the effect after a time: it goes back to its pool. Unity's <c>DestroyAfter</c>.</summary>
[GlobalClass]
public partial class VfxDestroyAfter : VfxBehaviour {
  [Export] public float Time;

  float _time;

  protected override void OnShow() {
    _time = 0;
  }

  protected override void OnUpdate(float deltaTime) {
    _time += deltaTime;
    if (_time < Time) {
      return;
    }
    if (Target is SkillViewObjectNode skill) {
      skill.Release();
    } else if (Target is AuraViewObjectNode aura) {
      aura.Release();
    } else {
      Target.GetParent().RemoveChild(Target);
      Pool.Return(Target);
    }
  }
}
