#if QUANTUM_SKILLS_LOADED
namespace Quantum.SkillsAddon.Tests {
  using System;
  using System.Collections.Generic;
  using Photon.Deterministic;
  using Quantum.Addons.Skills;
  using NUnit.Framework;
  using Assert = NUnit.Framework.Assert;
  using static SkillsEmulator;

  /// <summary>
  /// The sample AssetObject.Loaded: the config passes the callback to its modules and they to their nested ones. Only
  /// compiled with <c>dotnet run -p:QuantumSkillsLoaded=true</c>.
  /// </summary>
  public class SkillsLoadedTests {
    [Serializable]
    public class CountingEffect : SkillEffect {
      [NonSerialized] public int Loads;

#pragma warning disable CS0618
      internal override void Loaded(IResourceManager resourceManager, Native.Allocator allocator) => ++Loads;
#pragma warning restore CS0618

      internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets) {
      }
    }

    [Test]
    public void ASkillsModules_AreLoadedOnce_WithTheirNestedModules() {
      var effect = new CountingEffect();
      var skill = Skill(1001, s => s.Actions = new SkillAction[] { new ApplyEffectAction { Effect = effect, Target = new SelfEntityTarget() } });
      using var emulator = Create(skill);
      CreateCaster(emulator, skill);
      Assert.That(effect.Loads, Is.EqualTo(1));
    }
  }
}
#endif
