namespace SkillsTest {
  using System;
  using Godot;
  using Photon.Deterministic;
  using Quantum;
  using Quantum.Addons.Skills;

  /// <summary>
  /// The view of a capsule of the Skills test level: sends the input of a local player and reports the events of its
  /// <see cref="SkillsView"/> and <see cref="AurasView"/> to the <see cref="SkillsTestHud"/>. With
  /// <c>--skills-test-bot</c> (after <c>--</c>) local players press their skills at random, for unattended online runs.
  /// Main thread.
  /// </summary>
  public partial class SkillsTestPlayerView : QuantumEntityView {
    /// <summary>The user argument that lets local players play by themselves.</summary>
    const string BotArgument = "--skills-test-bot";

    static readonly Key[][] Keys = {
      new[] { Key.A, Key.D, Key.S, Key.W, Key.F, Key.G },
      new[] { Key.Left, Key.Right, Key.Down, Key.Up, Key.K, Key.L },
    };

    [Export] public SkillsView Skills;
    [Export] public AurasView Auras;

    readonly bool _bot = Array.IndexOf(OS.GetCmdlineUserArgs(), BotArgument) >= 0;
    SkillsTestHud _hud;
    int _slot;

    public override void _Ready() {
      base._Ready();
      _hud = GetTree().GetFirstNodeInGroup("skills_test_hud") as SkillsTestHud;
      Skills.SkillTriggered += (_, phase, _, config) => Report("Triggered", config, phase);
      Skills.SkillActivated += (_, phase, _, config) => Report("Activated", config, phase);
      Skills.SkillDeactivated += (_, phase, _, config) => Report("Deactivated", config, phase);
      Skills.SkillInterrupted += (_, phase, _, config, _) => Report("Interrupted", config, phase);
      Auras.AuraAdded += (_, phase, _, config, _) => Report("Added", config, phase);
      Auras.AuraRemoved += (_, phase, _, config) => Report("Removed", config, phase);
      Auras.AuraRefreshed += (_, phase, _, config, _, _, _) => Report("Refreshed", config, phase);
    }

    protected override void OnActivate(Frame frame) {
      var player = frame.Get<PlayerLink>(EntityRef).PlayerRef;
      _slot = Game.PlayerIsLocal(player) ? Game.GetLocalPlayers().IndexOf(player) : -1;
      if (_slot >= 0 && _slot < Keys.Length) {
        SubscribeCallback<CallbackPollInput>(OnPollInput);
      }
    }

    void OnPollInput(CallbackPollInput callback) {
      if (callback.PlayerSlot != Game.GetLocalPlayerSlots()[_slot]) {
        return;
      }
      var input = new Quantum.Input();
      if (_bot) {
        input.Fire = GD.Randf() < 0.05f;
        input.Jump = GD.Randf() < 0.02f;
      } else {
        // The camera looks along +z, so right on the screen is -x.
        var keys = Keys[_slot];
        input.MoveDirection = new FPVector2(Pressed(keys[0]) - Pressed(keys[1]), Pressed(keys[3]) - Pressed(keys[2]));
        input.Fire = Pressed(keys[4]) != 0;
        input.Jump = Pressed(keys[5]) != 0;
      }
      callback.SetInput(input, DeterministicInputFlags.Repeatable);
    }

    static int Pressed(Key key) => Godot.Input.IsPhysicalKeyPressed(key) ? 1 : 0;

    void Report(string name, AssetObject config, EEventPhase phase) {
      _hud?.Add(EntityRef, $"{config.Path.GetFile()} {name}", phase);
    }
  }
}
