namespace Quantum {
  using System;

  /// <summary>
  /// Creates a player's character from the avatar the player chose, when it is a player avatar of the game, as both
  /// games do when a player is added. A player chooses its avatar in its <see cref="RuntimePlayer"/>, which comes from
  /// that player's machine: any <see cref="AssetRef{T}"/>, also a missing asset, another kind of asset or an entity
  /// prototype the systems cannot run. A player avatar is an <see cref="EntityPrototype"/> of the asset database with what
  /// the systems read from a character, <see cref="Transform3D"/>, <see cref="KCC"/> and <see cref="Movement"/>, plus the
  /// game's own components. Any other choice plays as the level's <see cref="RuntimeConfig.DefaultPlayerAvatar"/>. The
  /// rule reads only the asset database and the session's data, so every client decides the same.
  /// </summary>
  public static unsafe class PlayerAvatar {
    /// <summary>
    /// Creates <paramref name="player"/>'s character, linked to it by a <see cref="PlayerLink"/>, from its chosen avatar,
    /// or from the default avatar when the choice is not a player avatar with <paramref name="gameComponents"/>. Returns
    /// <see cref="EntityRef.None"/> and logs a warning when neither is one (the level's runtime config is wrong).
    /// </summary>
    public static EntityRef Create(Frame frame, PlayerRef player, ComponentSet gameComponents) {
      var chosen = frame.GetPlayerData(player)?.PlayerAvatar ?? default;
      var avatar = chosen;
      if (!IsPlayerAvatar(frame, chosen, gameComponents)) {
        avatar = frame.RuntimeConfig.DefaultPlayerAvatar;
        if (!IsPlayerAvatar(frame, avatar, gameComponents)) {
          Log.Warn($"{nameof(PlayerAvatar)}: player {player} gets no character: neither its avatar {chosen} nor the {nameof(RuntimeConfig.DefaultPlayerAvatar)} {avatar} is a player avatar of this game.");
          return EntityRef.None;
        }
        if (chosen.IsValid) {
          Log.Warn($"{nameof(PlayerAvatar)}: player {player} chose {chosen}, which is not a player avatar of this game; it plays as the {nameof(RuntimeConfig.DefaultPlayerAvatar)} {avatar}.");
        }
      }
      var entity = frame.Create(avatar);
      frame.AddOrGet<PlayerLink>(entity, out var playerLink);
      playerLink->PlayerRef = player;
      return entity;
    }

    /// <summary>
    /// Whether <paramref name="avatar"/> is an entity prototype of the asset database with <see cref="Transform3D"/>,
    /// <see cref="KCC"/>, <see cref="Movement"/> and <paramref name="gameComponents"/>.
    /// </summary>
    public static bool IsPlayerAvatar(Frame frame, AssetRef<EntityPrototype> avatar, ComponentSet gameComponents) {
      if (!frame.TryFindAsset(avatar, out var prototype)) {
        return false;
      }
      var required = ComponentSet.Create<Transform3D, KCC, Movement>();
      required.UnionWith(gameComponents);
      var components = new ComponentSet();
      foreach (var component in prototype.Container.Components ?? Array.Empty<ComponentPrototype>()) {
        components.Add(component.ComponentTypeId);
      }
      return components.IsSupersetOf(required);
    }
  }
}
