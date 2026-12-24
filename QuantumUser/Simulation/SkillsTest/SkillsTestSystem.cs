namespace Quantum.SkillsTest {
  using Photon.Deterministic;
  using UnityEngine.Scripting;

  /// <summary>
  /// The gameplay of the Skills view test level (<c>SkillsTest/SkillsTest.tscn</c>): gives each player a capsule, moves
  /// it, and activates its first skill on Fire and its second on Jump. A <see cref="SilenceAuraConfig"/> aura interrupts
  /// its owner's skills and blocks new ones. Online, a player that casts before another player's silence reaches it
  /// predicts an activation that never happened, so the view's canceled events come from real mispredictions.
  /// </summary>
  [Preserve]
  public unsafe class SkillsTestSystem : SystemMainThread, ISignalOnPlayerAdded, ISignalOnPlayerRemoved, ISignalAuraAdded {
    /// <summary>Units per second.</summary>
    static readonly FP Speed = 4;

    /// <summary>Distance between two players' spawn positions.</summary>
    static readonly FP Spacing = 3;

    public override void Update(Frame frame) {
      foreach (var (entity, link) in frame.Unsafe.GetComponentBlockIterator<PlayerLink>()) {
        var input = frame.GetPlayerInput(link->PlayerRef);
        Move(frame, entity, input->MoveDirection);

        // The wasPressed state of an input holds for one tick.
        var skills = frame.Unsafe.GetPointer<Skills>(entity);
        if (frame.Unsafe.GetPointer<Auras>(entity)->HasAura<SilenceAuraConfig>(frame)) {
          continue;
        }
        if (input->Fire.WasPressed) {
          skills->ActivateSkill(frame, 0);
        }
        if (input->Jump.WasPressed) {
          skills->ActivateSkill(frame, 1);
        }
      }
    }

    static void Move(Frame frame, EntityRef entity, FPVector2 direction) {
      if (direction == default) {
        return;
      }
      // A client may send any value: never faster than the full speed.
      direction = FPVector2.ClampMagnitude(direction, 1);
      var transform = frame.Unsafe.GetPointer<Transform3D>(entity);
      transform->Position += direction.XOY * Speed * frame.DeltaTime;
      transform->Rotation = FPQuaternion.LookRotation(direction.XOY);
    }

    void ISignalOnPlayerAdded.OnPlayerAdded(Frame frame, PlayerRef player, bool firstTime) {
      var entity = frame.Create(frame.RuntimeConfig.DefaultPlayerAvatar);
      frame.Add(entity, new PlayerLink { PlayerRef = player });
      frame.Unsafe.GetPointer<Transform3D>(entity)->Position = new FPVector3(Spacing * (player._index % 2 == 0 ? 1 : -1) / 2, 0, Spacing * ((player._index - 1) / 2));
    }

    void ISignalOnPlayerRemoved.OnPlayerRemoved(Frame frame, PlayerRef player) {
      foreach (var (entity, link) in frame.Unsafe.GetComponentBlockIterator<PlayerLink>()) {
        if (link->PlayerRef == player) {
          frame.Destroy(entity);
        }
      }
    }

    void ISignalAuraAdded.AuraAdded(Frame frame, AuraRef aura, AssetRef config, SourceRef instigator) {
      if (frame.FindAsset<Quantum.Addons.Skills.AuraConfig>(config) is SilenceAuraConfig && frame.Unsafe.TryGetPointer(aura.Owner, out Skills* skills)) {
        skills->DeactivateAllSkills(frame);
      }
    }
  }
}
