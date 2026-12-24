namespace Quantum.Starter.Tests {
  using Quantum.Testing;
  using NUnit.Framework;
  using Assert = NUnit.Framework.Assert;
  using static StarterEmulator;

  /// <summary>
  /// Both games' <c>GameplaySystem</c>s create a player's character from the avatar its <see cref="RuntimePlayer"/> names
  /// only when it is a player avatar of the game (<see cref="PlayerAvatar"/>); any other choice plays as the level's
  /// default, and the systems run on the character it gets. Another player's data is that player's to write.
  /// </summary>
  public unsafe class PlayerAvatarTests {
    [TestCase(StarterGame.Platformer)]
    [TestCase(StarterGame.ThirdPersonCharacter)]
    public void AValidChoice_IsThePlayersCharacter(StarterGame game) {
      Assert.That(ViewOfCharacter(game, OtherAvatar), Is.EqualTo(ViewOf(OtherAvatar)));
    }

    [TestCase(StarterGame.Platformer)]
    [TestCase(StarterGame.ThirdPersonCharacter)]
    public void NoChoice_PlaysAsTheDefault(StarterGame game) {
      Assert.That(ViewOfCharacter(game, default), Is.EqualTo(ViewOf(DefaultOf(game))));
    }

    [TestCase(StarterGame.Platformer)]
    [TestCase(StarterGame.ThirdPersonCharacter)]
    public void AMissingPrototype_PlaysAsTheDefault(StarterGame game) {
      Assert.That(ViewOfCharacter(game, MissingAvatar), Is.EqualTo(ViewOf(DefaultOf(game))));
    }

    [TestCase(StarterGame.Platformer, -1L)]
    [TestCase(StarterGame.Platformer, long.MinValue)]
    [TestCase(StarterGame.Platformer, long.MaxValue)]
    [TestCase(StarterGame.ThirdPersonCharacter, -1L)]
    [TestCase(StarterGame.ThirdPersonCharacter, long.MinValue)]
    [TestCase(StarterGame.ThirdPersonCharacter, long.MaxValue)]
    public void AGuidOfAnyKind_ThatIsNoAsset_PlaysAsTheDefault(StarterGame game, long guid) {
      // the dynamic and runtime-generated kinds are looked up in the frame's dynamic assets
      Assert.That(ViewOfCharacter(game, new AssetGuid(guid)), Is.EqualTo(ViewOf(DefaultOf(game))));
    }

    [TestCase(StarterGame.Platformer)]
    [TestCase(StarterGame.ThirdPersonCharacter)]
    public void AnAssetThatIsNoEntityPrototype_PlaysAsTheDefault(StarterGame game) {
      Assert.That(ViewOfCharacter(game, new AssetRef<EntityPrototype>(KCCSettings)), Is.EqualTo(ViewOf(DefaultOf(game))));
    }

    [TestCase(StarterGame.Platformer)]
    [TestCase(StarterGame.ThirdPersonCharacter)]
    public void APrototypeWithoutKCC_PlaysAsTheDefault(StarterGame game) {
      Assert.That(ViewOfCharacter(game, AvatarWithoutKCC), Is.EqualTo(ViewOf(DefaultOf(game))));
    }

    [Test]
    public void Platformer_ACharacterWithoutPlatformerPlayer_PlaysAsTheDefault() {
      Assert.That(ViewOfCharacter(StarterGame.Platformer, CharacterAvatar), Is.EqualTo(ViewOf(PlatformerAvatar)));
    }

    [Test]
    public void ThirdPersonCharacter_APlatformerCharacter_IsThePlayersCharacter() {
      Assert.That(ViewOfCharacter(StarterGame.ThirdPersonCharacter, PlatformerAvatar), Is.EqualTo(ViewOf(PlatformerAvatar)));
    }

    [TestCase(StarterGame.Platformer)]
    [TestCase(StarterGame.ThirdPersonCharacter)]
    public void AnInvalidDefault_GivesAnInvalidChoiceNoCharacter_AndAValidChoiceItsCharacter(StarterGame game) {
      using var emulator = Create(game, defaultAvatar: MissingAvatar);
      emulator.AddPlayer(0, new RuntimePlayer { PlayerAvatar = AvatarWithoutKCC });
      emulator.AddPlayer(1, new RuntimePlayer { PlayerAvatar = OtherAvatar });
      emulator.Step(60);

      var f = emulator.Frame;
      Assert.That(CharacterOf(f, 0), Is.EqualTo(EntityRef.None), "player 0");
      Assert.That(f.Get<View>(CharacterOf(f, 1)).Current, Is.EqualTo(ViewOf(OtherAvatar)), "player 1");
    }

    [TestCase(StarterGame.Platformer)]
    [TestCase(StarterGame.ThirdPersonCharacter)]
    public void EveryClient_DecidesTheSame(StarterGame game) {
      using var client1 = WithEveryChoice(game);
      using var client2 = WithEveryChoice(game);

      Assert.That(client2.Frame.CalculateChecksum(), Is.EqualTo(client1.Frame.CalculateChecksum()));
    }

    /// <summary>An emulator of <paramref name="game"/> with one player of each choice, stepped a second.</summary>
    static FrameEmulator WithEveryChoice(StarterGame game) {
      var emulator = Create(game);
      var choices = new[] { OtherAvatar, MissingAvatar, AvatarWithoutKCC, new AssetRef<EntityPrototype>(KCCSettings) };
      for (var player = 0; player < choices.Length; ++player) {
        emulator.AddPlayer(player, new RuntimePlayer { PlayerAvatar = choices[player] });
      }
      emulator.Step(60);
      return emulator;
    }

    /// <summary>
    /// The view of the character a player who chose <paramref name="avatar"/> gets in <paramref name="game"/>, after a
    /// second of the game's systems on it with the player's input held forward and jumping.
    /// </summary>
    static AssetRef<EntityView> ViewOfCharacter(StarterGame game, AssetRef<EntityPrototype> avatar) {
      using var emulator = Create(game);
      emulator.AddPlayer(0, new RuntimePlayer { PlayerAvatar = avatar });
      emulator.SetInput(0, new Input { MoveDirection = new Photon.Deterministic.FPVector2(0, 1), Jump = true });
      emulator.Step(60);

      var f = emulator.Frame;
      var character = CharacterOf(f, 0);
      Assert.That(character, Is.Not.EqualTo(EntityRef.None), "the player has a character");
      Assert.That(f.ComponentCount<PlayerLink>(), Is.EqualTo(1), "one character");
      return f.Get<View>(character).Current;
    }

    static AssetRef<EntityPrototype> DefaultOf(StarterGame game) {
      return game == StarterGame.Platformer ? PlatformerAvatar : CharacterAvatar;
    }
  }
}
