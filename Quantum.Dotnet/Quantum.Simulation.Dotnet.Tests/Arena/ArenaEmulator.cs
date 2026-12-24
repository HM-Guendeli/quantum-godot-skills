namespace Quantum.SkillsAddon.Tests {
  using System;
  using System.Collections.Generic;
  using System.Linq;
  using Photon.Deterministic;
  using Quantum.Addons.Skills;
  using Quantum.Testing;

  /// <summary>
  /// The Arena as it runs in the game, without views: the converted map, simulation config, systems config, skills and
  /// prototypes. Player 0 is a Mage that stands 2 m in front of the dummy at (0, 0, 8) and faces it.
  /// </summary>
  public sealed unsafe class ArenaEmulator : IDisposable {
    public const int TicksPerSecond = 60;
    public const long Mage = 1420444199255397864;
    public const long Skeleton = 1315509130818126017;

    static readonly FPVector3 PlayerPosition = new FPVector3(0, 0, 6);

    public readonly FrameEmulator Emulator;
    public readonly AssetObject[] Assets;
    public readonly EntityRef Player;
    public readonly EntityRef Dummy;

    /// <summary>The events of every tick since the last <see cref="Step"/> call began.</summary>
    public readonly List<EventBase> Events = new();

    public Frame Frame => Emulator.Frame;
    public Attributes* DummyAttributes => Frame.Unsafe.GetPointer<Attributes>(Dummy);
    public Attributes* PlayerAttributes => Frame.Unsafe.GetPointer<Attributes>(Player);

    public ArenaEmulator(long avatar = Mage) {
      Assets = ArenaAssets.LoadAll();
      var map = Assets.OfType<Map>().Single();
      var simulationConfig = Assets.OfType<SimulationConfig>().Single();
      var systemsConfig = Assets.OfType<SystemsConfig>().Single();
      var runtimeConfig = new RuntimeConfig { SystemsConfig = systemsConfig, SimulationConfig = simulationConfig, Map = map, Seed = 1 };
      Emulator = new FrameEmulator(new FrameEmulator.Args {
        Systems = DeterministicSystemSetup.CreateSystems(runtimeConfig, simulationConfig, systemsConfig).ToArray(),
        SimulationConfig = simulationConfig,
        RuntimeConfig = runtimeConfig,
        SessionConfig = new DeterministicSessionConfig { PlayerCount = 2, UpdateFPS = TicksPerSecond },
        Map = map,
        Assets = Assets.Where(a => a != map && a != simulationConfig).ToArray(),
      });
      Emulator.AddPlayer(0, new RuntimePlayer { PlayerAvatar = new AssetGuid(avatar) });
      Step(2);
      foreach (var (entity, data) in Frame.GetComponentIterator<PlayerData>()) {
        Player = entity;
      }
      foreach (var (entity, attributes) in Frame.GetComponentIterator<Attributes>()) {
        if (entity != Player && Frame.Unsafe.GetPointer<Transform3D>(entity)->Position == new FPVector3(0, 0, 8)) {
          Dummy = entity;
        }
      }
      if (Player.IsValid) {
        Frame.Unsafe.GetPointer<Transform3D>(Player)->Teleport(Frame, PlayerPosition, FPQuaternion.Identity);
        Frame.Unsafe.GetPointer<ArenaMovement>(Player)->FacingYaw = 0;
      }
      Step(TicksPerSecond / 2);   // lands
    }

    public T Asset<T>(string displayName) where T : SkillConfig => Assets.OfType<T>().Single(a => a.DisplayName == displayName);

    /// <summary>Gives the player the skill if it does not have it, and presses it, aimed at <paramref name="aim"/>.</summary>
    public void Use(SkillConfig config, FPVector3 aim) {
      var skills = Frame.Unsafe.GetPointer<Quantum.Skills>(Player);
      if (!skills->HasSkill(Frame, config.Guid)) {
        skills->AddSkill(Frame, config.Guid);
      }
      if (!skills->TryGetSkill(Frame, config.Guid, out Skill* skill)) {
        throw new InvalidOperationException($"the player has no {config.DisplayName}");
      }
      Emulator.AddCommand(0, new ActivateSkillCommand { Skill = skill->Reference, Position = aim });
    }

    public void Step(int ticks) {
      Events.Clear();
      for (var i = 0; i < ticks; ++i) {
        Emulator.Step();
        Events.AddRange(Emulator.Events);
      }
    }

    public IEnumerable<EventDamage> DamageTo(EntityRef entity) => Events.OfType<EventDamage>().Where(e => e.Entity == entity);

    public void Dispose() => Emulator.Dispose();
  }
}
