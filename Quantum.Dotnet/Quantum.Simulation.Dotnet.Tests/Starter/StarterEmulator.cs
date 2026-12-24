namespace Quantum.Starter.Tests {
  using System.Collections.Generic;
  using Photon.Deterministic;
  using Quantum.Core;
  using Quantum.Prototypes;
  using Quantum.Testing;

  /// <summary>
  /// <see cref="FrameEmulator"/>s that run a game's player systems (as its <c>SystemsConfig</c> lists them, without the
  /// culling, coins and falling platforms) with the tests' avatars: entity prototypes built in code, as the baker builds
  /// them from the player scenes, each with its own view so a test sees which one a character was made from.
  /// </summary>
  public static class StarterEmulator {
    /// <summary>Players of every emulator.</summary>
    public const int Players = 4;

    /// <summary>The Platformer's player avatar, the Platformer level's default: a character with <c>PlatformerPlayer</c>.</summary>
    public static readonly AssetRef<EntityPrototype> PlatformerAvatar = new AssetGuid(2001);

    /// <summary>The Third Person Character's player avatar, its level's default: a character without <c>PlatformerPlayer</c>.</summary>
    public static readonly AssetRef<EntityPrototype> CharacterAvatar = new AssetGuid(2002);

    /// <summary>Another Platformer character, a player avatar of both games.</summary>
    public static readonly AssetRef<EntityPrototype> OtherAvatar = new AssetGuid(2003);

    /// <summary>A Platformer character without a <c>KCC</c>.</summary>
    public static readonly AssetRef<EntityPrototype> AvatarWithoutKCC = new AssetGuid(2004);

    /// <summary>No asset has this GUID.</summary>
    public static readonly AssetRef<EntityPrototype> MissingAvatar = new AssetGuid(2999);

    /// <summary>The characters' KCC settings: an asset, but not an entity prototype.</summary>
    public static readonly AssetGuid KCCSettings = new AssetGuid(2010);

    /// <summary>The view of the avatar with GUID <paramref name="avatar"/>.</summary>
    public static AssetRef<EntityView> ViewOf(AssetRef<EntityPrototype> avatar) {
      return new AssetGuid(avatar.Id.Value + 100);
    }

    /// <summary>The players' spawn point of the Platformer.</summary>
    public static readonly FPVector3 SpawnPosition = new FPVector3(0, 1, 0);

    /// <summary>
    /// An emulator of <paramref name="game"/> whose runtime config names <paramref name="defaultAvatar"/> as the
    /// <c>DefaultPlayerAvatar</c>, or the game's own avatar.
    /// </summary>
    public static FrameEmulator Create(StarterGame game, AssetRef<EntityPrototype>? defaultAvatar = null) {
      var platformer = game == StarterGame.Platformer;
      var systems = new List<SystemBase> { new PhysicsSystem3D(), new EntityPrototypeSystem(), new PlayerConnectedSystem() };
      systems.Add(platformer ? new Platformer.GameplaySystem() : new ThirdPersonCharacter.GameplaySystem());
      systems.Add(new MovementSystem());
      systems.Add(new KCCSystem());
      return new FrameEmulator(new FrameEmulator.Args {
        Systems = systems.ToArray(),
        SimulationConfig = FrameEmulator.CreateSimulationConfig(),
        RuntimeConfig = new RuntimeConfig { DefaultPlayerAvatar = defaultAvatar ?? (platformer ? PlatformerAvatar : CharacterAvatar) },
        SessionConfig = new DeterministicSessionConfig { PlayerCount = Players, UpdateFPS = 60 },
        Map = platformer ? PlatformerMap() : AssetObject.Create<Map>(),
        Assets = new AssetObject[] {
          AssetObject.Create<KCCSettings>(settings => {
            settings.Guid = KCCSettings;
            settings.Processors = new List<AssetRef<KCCProcessor>>();
          }),
          Avatar(PlatformerAvatar, new KCCPrototype { Settings = KCCSettings }, new MovementPrototype { JumpForce = 5 }, new PlatformerPlayerPrototype()),
          Avatar(CharacterAvatar, new KCCPrototype { Settings = KCCSettings }, new MovementPrototype { JumpForce = 5 }),
          Avatar(OtherAvatar, new KCCPrototype { Settings = KCCSettings }, new MovementPrototype { JumpForce = 7 }, new PlatformerPlayerPrototype()),
          Avatar(AvatarWithoutKCC, new MovementPrototype { JumpForce = 5 }, new PlatformerPlayerPrototype()),
        },
      });
    }

    /// <summary>The character of <paramref name="player"/>, or <see cref="EntityRef.None"/>.</summary>
    public static EntityRef CharacterOf(Frame f, PlayerRef player) {
      foreach (var (entity, link) in f.GetComponentIterator<PlayerLink>()) {
        if (link.PlayerRef == player) {
          return entity;
        }
      }
      return EntityRef.None;
    }

    /// <summary>The Platformer's map: its one map entity, the <c>PlatformerGameplay</c> singleton, as the level has it.</summary>
    static Map PlatformerMap() {
      return AssetObject.Create<Map>(map => {
        map.MapEntities = new[] {
          ComponentPrototypeSet.FromArray(new ComponentPrototype[] {
            new PlatformerGameplayPrototype { MinCoinsToWin = 10, GameOverTime = 3, SpawnPosition = SpawnPosition, SpawnRadius = 2 },
          }),
        };
      });
    }

    /// <summary>An avatar at the origin with <paramref name="components"/> and its own view (<see cref="ViewOf"/>).</summary>
    static EntityPrototype Avatar(AssetRef<EntityPrototype> guid, params ComponentPrototype[] components) {
      var all = new List<ComponentPrototype> { new Transform3DPrototype(), new ViewPrototype { Current = ViewOf(guid) } };
      all.AddRange(components);
      return AssetObject.Create<EntityPrototype>(prototype => {
        prototype.Guid = guid.Id;
        prototype.Container = ComponentPrototypeSet.FromArray(all.ToArray());
      });
    }
  }
}
