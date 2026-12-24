namespace Quantum.SkillsAddon.Tests {
  using System.Linq;
  using Photon.Deterministic;
  using Quantum.Addons.Skills;
  using NUnit.Framework;
  using Assert = NUnit.Framework.Assert;
  using static SkillsEmulator;

  /// <summary>
  /// The Quantum Skills simulation, copied unchanged from the Unity addon, runs on the Godot build of the engine:
  /// skills activate, go on cooldown and refresh, actions add auras, auras stack, tick and expire, and two runs agree.
  /// </summary>
  public unsafe class SkillsTests {
    [Test]
    public void APrototypesSkills_AreAddedInOrder() {
      var first = Skill(1001);
      var second = Skill(1002);
      using var emulator = Create(first, second);
      var caster = CreateCaster(emulator, first, second);

      var skills = SkillsOf(emulator, caster);
      Assert.That(skills->TryGetSkill(emulator.Frame, 0, out Quantum.Skill* skill0), Is.True, "index 0");
      Assert.That(skill0->Config.Id, Is.EqualTo(first.Guid));
      Assert.That(skills->TryGetSkill(emulator.Frame, 1, out Quantum.Skill* skill1), Is.True, "index 1");
      Assert.That(skill1->Config.Id, Is.EqualTo(second.Guid));
    }

    [Test]
    public void ASkill_Activates_IsOnCooldown_ThenRefreshes() {
      var config = Skill(1001, c => c.Cooldown = 1);
      using var emulator = Create(config);
      var caster = CreateCaster(emulator, config);

      var result = SkillsOf(emulator, caster)->ActivateSkill(emulator.Frame, 0);
      Assert.That(result.Code, Is.EqualTo(SkillResult.Success), "first activation");

      var activated = StepAndCollect<EventSkillActivated>(emulator, 1);
      Assert.That(activated.Count, Is.EqualTo(1), "Activated event");

      result = SkillsOf(emulator, caster)->ActivateSkill(emulator.Frame, 0);
      Assert.That(result.Code, Is.EqualTo(SkillResult.OnCooldown), "second activation during the cooldown");

      var refreshed = StepAndCollect<EventSkillRefreshed>(emulator, Ticks(1) + 1);
      Assert.That(refreshed.Count, Is.EqualTo(1), "Refreshed event when the cooldown ends");
      Assert.That(SkillsOf(emulator, caster)->CanActivateSkill(emulator.Frame, 0).Code, Is.EqualTo(SkillResult.Success), "after the cooldown");
    }

    [Test]
    public void ASkillAction_AddsAnAura_WhichExpiresAfterItsDuration() {
      var aura = Aura(2001, a => a.Duration = FP._0_50);
      var skill = Skill(1001, s => s.Actions = new SkillAction[] { AddAuraToSelf(aura) });
      using var emulator = Create(skill, aura);
      var caster = CreateCaster(emulator, skill);

      SkillsOf(emulator, caster)->ActivateSkill(emulator.Frame, 0);
      var added = StepAndCollect<EventAuraAdded>(emulator, 1);
      Assert.That(added.Count, Is.EqualTo(1), "AuraAdded event");
      Assert.That(AurasOf(emulator, caster)->HasAura(emulator.Frame, aura.Guid), Is.True, "aura after the activation");

      var removed = StepAndCollect<EventAuraRemoved>(emulator, Ticks(FP._0_50) + 1);
      Assert.That(removed.Count, Is.EqualTo(1), "AuraRemoved event");
      Assert.That(AurasOf(emulator, caster)->HasAura(emulator.Frame, aura.Guid), Is.False, "aura after its duration");
    }

    [Test]
    public void AnAura_StacksUpToMaxStacks_ForTheSameInstigator() {
      var aura = Aura(2001, a => {
        a.Duration = 10;
        a.StackPolicy = EAuraStackPolicy.Instigator;
        a.MaxStacks = 3;
      });
      using var emulator = Create(aura);
      var caster = CreateCaster(emulator);

      for (int i = 0; i < 5; ++i) {
        AurasOf(emulator, caster)->AddAura(emulator.Frame, aura.Guid, caster);
        emulator.Step();
      }

      var auras = AurasOf(emulator, caster);
      Assert.That(auras->TryGetAura(emulator.Frame, aura.Guid, out Quantum.Aura* instance), Is.True);
      Assert.That(instance->Stacks, Is.EqualTo(3), "stacks capped at MaxStacks");
      Assert.That(emulator.Frame.ResolveList(auras->Active).Count, Is.EqualTo(1), "one aura, stacked");
    }

    [Test]
    public void AnAura_TicksEveryInterval_WhileItLasts() {
      // Each tick of "ticking" adds one stack of "counter" (instigator: the ticking aura's owner), so its stacks count the ticks.
      var counter = Aura(2002, a => {
        a.Duration = 100;
        a.StackPolicy = EAuraStackPolicy.Any;
        a.MaxStacks = 255;
      });
      var ticking = Aura(2001, a => {
        a.Duration = 1;
        a.TickInterval = FP._0_25;
        a.InitialTickOffset = 1;   // the first tick after a full interval
        a.OnTickEffects = new SkillEffect[] { new AddAuraEffect { Config = new AssetRef<AuraConfig>(counter.Guid) } };
      });
      using var emulator = Create(ticking, counter);
      var caster = CreateCaster(emulator);

      AurasOf(emulator, caster)->AddAura(emulator.Frame, ticking.Guid, caster);
      emulator.Step(Ticks(2));

      var auras = AurasOf(emulator, caster);
      Assert.That(auras->HasAura(emulator.Frame, ticking.Guid), Is.False, "ticking aura expired");
      Assert.That(auras->TryGetAura(emulator.Frame, counter.Guid, out Quantum.Aura* count), Is.True, "counter aura");
      Assert.That(count->Stacks, Is.EqualTo(4), "4 ticks in 1 s at 0.25 s");
    }

    [Test]
    public void TwoRuns_HaveTheSameChecksumEveryTick() {
      ulong[] Run() {
        var aura = Aura(2001, a => { a.Duration = FP._0_50; a.TickInterval = FP._0_10; });
        var skill = Skill(1001, s => { s.Cooldown = FP._0_25; s.Actions = new SkillAction[] { AddAuraToSelf(aura) }; });
        using var emulator = Create(skill, aura);
        var caster = CreateCaster(emulator, skill);
        var checksums = new ulong[Ticks(3)];
        for (int i = 0; i < checksums.Length; ++i) {
          SkillsOf(emulator, caster)->ActivateSkill(emulator.Frame, 0);   // succeeds whenever the cooldown allows
          emulator.Step();
          checksums[i] = emulator.Frame.CalculateChecksum();
        }
        return checksums;
      }

      var first = Run();
      var second = Run();
      Assert.That(second, Is.EqualTo(first));
      Assert.That(first.Distinct().Count(), Is.GreaterThan(1), "the state changed during the run");
    }
  }
}
