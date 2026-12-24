namespace Quantum.SkillsAddon.Tests {
  using System.Linq;
  using Photon.Deterministic;
  using Quantum.Addons.Skills;
  using NUnit.Framework;
  using Assert = NUnit.Framework.Assert;

  /// <summary>
  /// The Arena sample's simulation on its converted assets. The expected numbers are those of the sample's own skill
  /// descriptions, so a value that was converted wrongly shows here.
  /// </summary>
  public unsafe class ArenaTests {
    static readonly FPVector3 DummyPosition = new FPVector3(0, 0, 8);

    [TestCase(ArenaEmulator.Mage)]
    [TestCase(ArenaEmulator.Skeleton)]
    public void ThePlayer_IsCreatedFromItsAvatar_AndStandsOnTheMap(long avatar) {
      using var arena = new ArenaEmulator(avatar);
      Assert.That(arena.Player.IsValid, Is.True, "player");
      Assert.That(arena.Dummy.IsValid, Is.True, "dummy, a map entity");
      Assert.That(arena.PlayerAttributes->CurrentHealth, Is.EqualTo((FP)5000));
      Assert.That(arena.Frame.ComponentCount<SpawnPoint>(), Is.EqualTo(4));
      Assert.That(arena.Frame.ComponentCount<SkillZone>(), Is.EqualTo(5));
      arena.Step(60);
      Assert.That(arena.Frame.Unsafe.GetPointer<Transform3D>(arena.Player)->Position.Y.AsFloat, Is.EqualTo(0f).Within(0.1f), "stands on the ground");
      Assert.That((bool)arena.Frame.Unsafe.GetPointer<ArenaMovement>(arena.Player)->IsGrounded, Is.True, "grounded");
    }

    [Test]
    public void ThePlayer_WalksAtItsBaseSpeed() {
      using var arena = new ArenaEmulator();
      arena.Emulator.SetInput(0, new Input { MoveDirection = new FPVector2(0, -1) });
      arena.Step(30);
      var before = arena.Frame.Unsafe.GetPointer<Transform3D>(arena.Player)->Position.Z;
      arena.Step(30);
      var walked = before - arena.Frame.Unsafe.GetPointer<Transform3D>(arena.Player)->Position.Z;
      Assert.That(walked.AsFloat, Is.EqualTo(3f).Within(0.2f), "6 m/s for half a second");
    }

    [Test]
    public void UseSkillInput_ActivatesTheSkill() {
      using var arena = new ArenaEmulator();
      var slash = arena.Asset<SkillConfig>("Slash");
      var skills = arena.Frame.Unsafe.GetPointer<Quantum.Skills>(arena.Player);
      Assert.That(skills->TryGetSkill(arena.Frame, slash.Guid, out Skill* skill), Is.True);
      arena.Emulator.SetInput(0, new Input { UseSkill = skill->Reference });
      arena.Step(2);
      Assert.That(arena.DamageTo(arena.Dummy).Select(e => e.Amount), Is.EqualTo(new FP[] { 70 }), "one hit of 70, once per press");
    }

    [Test]
    public void Fireball_FliesAndExplodes_ForItsDamage() {
      using var arena = new ArenaEmulator();
      arena.Use(arena.Asset<SkillConfig>("Fireball"), DummyPosition);
      arena.Step(80);
      Assert.That(arena.DamageTo(arena.Dummy), Is.Empty, "during the 1.5 s cast");
      arena.Step(60);
      Assert.That(arena.DamageTo(arena.Dummy).Select(e => e.Amount), Is.EqualTo(new FP[] { 250 }));
      Assert.That(arena.Frame.ComponentCount<SkillProjectile>(), Is.EqualTo(0), "the projectile is gone");
    }

    [Test]
    public void Firestorm_BurstsIntoThreeEmbers() {
      using var arena = new ArenaEmulator();
      arena.Use(arena.Asset<SkillConfig>("Firestorm"), DummyPosition);
      var most = 0;
      var hits = 0;
      for (var i = 0; i < 300; ++i) {
        arena.Step(1);
        most = System.Math.Max(most, arena.Frame.ComponentCount<Ballistic>());
        hits += arena.DamageTo(arena.Dummy).Count(e => e.Amount == 2000);
      }
      Assert.That(hits, Is.EqualTo(1), "the meteor's 2000 damage");
      Assert.That(most, Is.EqualTo(3), "embers");
      Assert.That(arena.Frame.ComponentCount<SkillProjectile>(), Is.EqualTo(0));
    }

    [Test]
    public void ToxicCloud_DamagesEverySecond_AndDisappears() {
      using var arena = new ArenaEmulator();
      arena.Use(arena.Asset<SkillConfig>("Toxic Cloud"), DummyPosition);
      arena.Step(60 * 11);
      var hits = arena.DamageTo(arena.Dummy).ToList();
      Assert.That(hits.Select(e => e.Amount).Distinct(), Is.EqualTo(new FP[] { 180 }));
      Assert.That(hits.Count, Is.InRange(8, 9), "one per second for 8 s");
      Assert.That(arena.Frame.ComponentCount<SkillZone>(), Is.EqualTo(5), "only the map's zones are left");
    }

    [Test]
    public void TheMapsLavaVent_BurnsWhoeverStandsInIt() {
      using var arena = new ArenaEmulator();
      arena.Frame.Unsafe.GetPointer<Transform3D>(arena.Player)->Teleport(arena.Frame, new FPVector3(6, 0, 14), FPQuaternion.Identity);
      arena.Step(90);
      Assert.That(arena.DamageTo(arena.Player).Select(e => e.Amount), Has.Some.EqualTo((FP)150));
    }

    /// <summary>Every skill of the sample runs on the converted data: any missing asset or broken module logs an error, which fails the test.</summary>
    [Test]
    public void EverySkill_CanBeUsed() {
      Assert.Multiple(() => {
        foreach (var name in ArenaAssets.LoadAll().OfType<SkillConfig>().Select(s => s.Label()).OrderBy(n => n)) {
          using var arena = new ArenaEmulator();
          var config = arena.Assets.OfType<SkillConfig>().Single(s => s.Label() == name);
          if (config.DisplayName == "Cleanse") {
            continue;   // needs an aura: Cleanse_OnlyWorksAgainstBlight
          }
          arena.Use(config, DummyPosition);
          arena.Step(60 * 4);
          Assert.That(arena.Events.OfType<EventSkillActivated>().Any(), Is.True, name + " activates");
        }
      });
    }

    [Test]
    public void Cleanse_OnlyWorksAgainstBlight() {
      using var arena = new ArenaEmulator();
      var cleanse = arena.Asset<SkillConfig>("Cleanse");
      var blight = arena.Assets.OfType<AuraConfig>().Single(a => a.DisplayName == "Blight");
      arena.Use(cleanse, default);
      arena.Step(30);
      Assert.That(arena.Events.OfType<EventSkillActivated>(), Is.Empty, "without Blight");

      arena.Frame.Unsafe.GetPointer<Quantum.Auras>(arena.Player)->AddAura(arena.Frame, blight.Guid, arena.Dummy);
      arena.Step(1);
      arena.Use(cleanse, default);
      arena.Step(120);
      Assert.That(arena.Events.OfType<EventSkillActivated>().Count(), Is.EqualTo(1), "with Blight");
      Assert.That(arena.Frame.Unsafe.GetPointer<Quantum.Auras>(arena.Player)->HasAura(arena.Frame, blight.Guid), Is.False, "Blight is removed");
    }

    [Test]
    public void TwoRuns_HaveTheSameChecksumEveryTick() {
      ulong[] Run() {
        using var arena = new ArenaEmulator();
        var checksums = new ulong[600];
        var skills = new[] { "Fireball", "Firestorm", "Toxic Cloud", "Chakram" };
        for (var i = 0; i < checksums.Length; ++i) {
          if (i % 150 == 0) {
            arena.Use(arena.Asset<SkillConfig>(skills[i / 150]), DummyPosition);
          }
          arena.Step(1);
          checksums[i] = arena.Frame.CalculateChecksum();
        }
        return checksums;
      }
      Assert.That(Run(), Is.EqualTo(Run()));
    }
  }

  static class SkillConfigNames {
    public static string Label(this SkillConfig config) => $"{config.DisplayName} ({config.Guid})";
  }
}
