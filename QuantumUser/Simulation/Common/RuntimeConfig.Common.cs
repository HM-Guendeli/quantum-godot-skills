namespace Quantum {
  /// <summary>The part of the runtime config both games share.</summary>
  public partial class RuntimeConfig {
    /// <summary>
    /// The level's player avatar: the character a player plays as when its <see cref="RuntimePlayer.PlayerAvatar"/> is
    /// not a player avatar of the game (<see cref="PlayerAvatar"/>).
    /// </summary>
    public AssetRef<EntityPrototype> DefaultPlayerAvatar;
  }
}
