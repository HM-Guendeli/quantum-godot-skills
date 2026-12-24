namespace Quantum.SkillsAddon.Tests {
  using System;
  using System.Collections.Generic;
  using Photon.Deterministic;
  using Quantum.Core;
  using Quantum.Addons.Skills;
  using Quantum.Prototypes;
  using Quantum.Testing;

  /// <summary>
  /// A frame emulator with the two systems of the Quantum Skills addon (<see cref="SkillSystem"/>, <see cref="AuraSystem"/>)
  /// at 60 ticks per second, and helpers that build skill and aura configs and a caster entity with <c>Skills</c> and <c>Auras</c>.
  /// </summary>
  public static unsafe class SkillsEmulator {
    public const int TicksPerSecond = 60;

    public static FrameEmulator Create(params AssetObject[] assets) {
      return new FrameEmulator(new FrameEmulator.Args {
        Systems = new SystemBase[] { new EntityPrototypeSystem(), new SkillSystem(), new AuraSystem() },
        SimulationConfig = FrameEmulator.CreateSimulationConfig(),
        RuntimeConfig = new RuntimeConfig(),
        SessionConfig = new DeterministicSessionConfig { PlayerCount = 1, UpdateFPS = TicksPerSecond },
        Map = AssetObject.Create<Map>(),
        Assets = assets,
      });
    }

    /// <summary>A skill config with no global cooldown, so a test only sees the cooldown it sets.</summary>
    public static SkillConfig Skill(long guid, Action<SkillConfig> init = null) {
      return AssetObject.Create<SkillConfig>(config => {
        config.Guid = new AssetGuid(guid);
        config.UseGlobalCooldown = false;
        init?.Invoke(config);
      });
    }

    public static AuraConfig Aura(long guid, Action<AuraConfig> init = null) {
      return AssetObject.Create<AuraConfig>(config => {
        config.Guid = new AssetGuid(guid);
        init?.Invoke(config);
      });
    }

    /// <summary>An <see cref="ApplyEffectAction"/> that adds <paramref name="aura"/> to the skill's owner when the skill activates.</summary>
    public static ApplyEffectAction AddAuraToSelf(AuraConfig aura) {
      return new ApplyEffectAction {
        Phase = ESkillActionPhase.Activate,
        Effect = new AddAuraEffect { Config = new AssetRef<AuraConfig>(aura.Guid) },
        Target = new SelfEntityTarget(),
      };
    }

    /// <summary>Creates an entity with <c>Skills</c> (holding <paramref name="skills"/> in this order) and <c>Auras</c>, and steps once to initialize them.</summary>
    public static EntityRef CreateCaster(FrameEmulator emulator, params SkillConfig[] skills) {
      var refs = new AssetRef<SkillConfig>[skills.Length];
      for (int i = 0; i < skills.Length; ++i) {
        refs[i] = new AssetRef<SkillConfig>(skills[i].Guid);
      }
      var prototype = emulator.CreateAndAddAsset<EntityPrototype>(p => {
        p.Container = ComponentPrototypeSet.FromArray(new ComponentPrototype[] {
          new Transform3DPrototype(),
          new SkillsPrototype { Skills = refs },
          new AurasPrototype(),
        });
      });
      var entity = emulator.Frame.Create(prototype);
      emulator.Step();
      return entity;
    }

    public static Quantum.Skills* SkillsOf(FrameEmulator emulator, EntityRef entity) => emulator.Frame.Unsafe.GetPointer<Quantum.Skills>(entity);
    public static Quantum.Auras* AurasOf(FrameEmulator emulator, EntityRef entity) => emulator.Frame.Unsafe.GetPointer<Quantum.Auras>(entity);

    public static int Ticks(FP seconds) => (seconds * TicksPerSecond).AsInt;

    /// <summary>Steps one tick at a time and collects the events of each step (the emulator keeps only the last step's).</summary>
    public static List<T> StepAndCollect<T>(FrameEmulator emulator, int ticks) where T : EventBase {
      var collected = new List<T>();
      for (int i = 0; i < ticks; ++i) {
        emulator.Step();
        foreach (var e in emulator.Events) {
          if (e is T t) {
            collected.Add(t);
          }
        }
      }
      return collected;
    }
  }
}
