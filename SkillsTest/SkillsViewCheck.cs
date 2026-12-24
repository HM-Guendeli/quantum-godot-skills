namespace SkillsTest {
  using System;
  using System.Collections.Generic;
  using System.Linq;
  using System.Reflection;
  using System.Threading.Tasks;
  using Godot;
  using Quantum;
  using Quantum.Addons.Skills;

  /// <summary>
  /// The headless check of <see cref="SkillsView"/> and <see cref="AurasView"/>; exit code 0 when every check passes:
  /// <code>godot --headless --path . res://SkillsTest/SkillsViewCheck.tscn</code>
  /// It plays the Skills test level offline. A local session never mispredicts, so besides real skills (key presses) the
  /// check publishes predicted events of its own on the global dispatchers, and confirms or cancels them with the
  /// engine's callbacks, as an online session does after a rollback. The callbacks and events have internal
  /// constructors, hence the reflection. Main thread.
  /// </summary>
  public partial class SkillsViewCheck : Node {
    const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    Node _level;
    EntityViewManager _manager;
    SkillsTestPlayerView _view;
    int _failures;
    int _checks;
    int _tick = 1_000_000;

    QuantumGame Game => _view.Game;

    public override async void _Ready() {
      ProcessMode = ProcessModeEnum.Always;
      try {
        await Run();
      } catch (Exception e) {
        ++_failures;
        GD.PrintErr($"Skills view check: {e}");
      }
      GD.Print($"Skills view check: {_checks - _failures} of {_checks} checks passed.");
      GetTree().Quit(_failures == 0 && _checks > 0 ? 0 : 1);
    }

    async Task Run() {
      _level = GD.Load<PackedScene>("res://SkillsTest/SkillsTest.tscn").Instantiate();
      AddChild(_level);
      _level.ProcessMode = ProcessModeEnum.Pausable;
      _manager = _level.GetNode<EntityViewManager>("Views");
      Check(await Until(() => Views().Count() == 2, 10), "both players have a view");
      _view = Views().First(v => Game0(v).PlayerIsLocal(Player(v)) && Player(v)._index == 1);

      await MispredictedSpawn();
      await ConfirmedAfterTheSkillEnded();
      await RealSkill();
      await CanceledInterruption();
      await UnattachedObject();
      await MispredictedAura();
      await PausedTree();
      await Pooling();
      await Teardown();
    }

    async Task MispredictedSpawn() {
      var trigger = SkillEvent<EventSkillTriggered>(0);
      Publish(trigger);
      var cast = Objects("ShieldCast").SingleOrDefault();
      Check(cast is { IsSpawned: true } && cast.GetParent() == _view.GetParent(), "a predicted event spawns its object, attached to the player");
      var reason = EDespawnReason.None;
      var delay = 0f;
      cast.Deinitialized += (r, d) => (reason, delay) = (r, d);
      Cancel(trigger);
      Check(reason == EDespawnReason.Mispredicted && Mathf.IsEqualApprox(delay, 0.4f), "a canceled event despawns it as mispredicted, with the cancel time");
      await Seconds(0.2);
      Check(Objects("ShieldCast").Any(), "the object stays during the cancel time");
      await Seconds(0.4);
      Check(!Objects("ShieldCast").Any(), "the object is freed after the cancel time");
    }

    async Task ConfirmedAfterTheSkillEnded() {
      var trigger = SkillEvent<EventSkillTriggered>(0);
      Publish(trigger);
      Confirm(trigger);
      Check(Objects("ShieldCast").SingleOrDefault() is { IsSpawned: false }, "a confirmed event of a skill that is not active any more despawns the object");
      await Seconds(0.5);
      Check(!Objects("ShieldCast").Any(), "the object is freed after the destroy delay");
    }

    async Task RealSkill() {
      await Press(Key.F);
      Check(await Until(() => Objects("ShieldCast").Count == 1, 1), "the cast object of a real skill");
      Check(await Until(() => Objects("Shield").Count == 1, 2), "the active object of a real skill");
      Check(Objects("ShieldCast").Count == 1, "an object spawned on Triggered lasts while the skill is active");
      Check(AuraObjects("AuraShielded").Count == 1, "the aura object of a real aura");
      Check(await Until(() => Objects("Shield").Count == 0 && Objects("ShieldCast").Count == 0, 3), "both objects go when the skill ends");
      Check(await Until(() => AuraObjects("AuraShielded").Count == 0, 4), "the aura object goes when the aura ends");
    }

    async Task CanceledInterruption() {
      await Seconds(1);
      await Press(Key.F);
      Check(await Until(() => Objects("Shield").Count == 1, 2), "the skill is active");
      var shield = Objects("Shield").Single();
      var interruption = SkillEvent<EventSkillInterrupted>(0);
      Publish(interruption);
      Cancel(interruption);
      _view.Skills.Synchronize();
      Check(Objects("Shield").SingleOrDefault() == shield && shield.IsSpawned, "a mispredicted interruption keeps the object of the running skill");
      Check(await Until(() => Objects("Shield").Count == 0, 4), "the object still goes when the skill ends");
      await Until(() => AuraObjects("AuraShielded").Count == 0, 4);
    }

    async Task UnattachedObject() {
      var activation = SkillEvent<EventSkillActivated>(1);
      Publish(activation);
      var pulse = Objects("Pulse").SingleOrDefault();
      Check(pulse?.GetParent() == _manager, "an unattached object is a child of the view manager");
      Check(pulse != null && pulse.GlobalPosition.IsEqualApprox(((Node3D)_view.GetParent()).GlobalPosition), "it is spawned at the player's position");
      Confirm(activation);
      Check(pulse is { IsSpawned: true }, "a confirmed object without AutoDespawn is left alone");
      await Seconds(0.8);
      Check(!Objects("Pulse").Any(), "it frees itself");
    }

    async Task MispredictedAura() {
      var config = (AuraConfig)Game.Frames.Verified.FindAsset(((ApplyEffectAction)Config(0).Actions[0]).Effect is AddAuraEffect add ? add.Config : default);
      var added = Create<EventAuraAdded>();
      added.Aura = new AuraRef { Owner = _view.EntityRef, Id = 1_000_000 };
      added.Config = config;
      Publish(added);
      Check(AuraObjects("AuraShielded").Count == 1, "a predicted aura spawns its object");
      Cancel(added);
      Check(AuraObjects("AuraShielded").SingleOrDefault() is { IsSpawned: false }, "a canceled aura despawns it");
      await Seconds(0.6);
      Check(AuraObjects("AuraShielded").Count == 0, "the aura object is freed");
    }

    async Task PausedTree() {
      GetTree().Paused = true;
      await Frames(2);
      var trigger = SkillEvent<EventSkillTriggered>(0);
      Publish(trigger);
      Check(Objects("ShieldCast").Count == 1, "events reach the view while the tree is paused");
      Cancel(trigger);
      GetTree().Paused = false;
      await Seconds(0.7);
      Check(Objects("ShieldCast").Count == 0, "a cancellation in the pause leaves no object behind");
    }

    async Task Pooling() {
      var pool = new Pool();
      SkillsView.Pool = pool;
      try {
        for (var i = 0; i < 2; ++i) {
          var trigger = SkillEvent<EventSkillTriggered>(0);
          Publish(trigger);
          Check(Objects("ShieldCast").SingleOrDefault() is { IsSpawned: true }, "a pooled object is spawned");
          Cancel(trigger);
          Check(await Until(() => pool.Free.Count == 1, 1) && pool.Free.Peek().GetParent() == null, "it returns to the pool without a parent");
        }
        Check(pool.Created == 1, "the pool reuses the instance");
        Check(pool.Path == "res://SkillsTest/Vfx/ShieldCast.tscn", "the scene has the path a pool uses as its key");
        GD.Print("Skills view check: the next error is expected.");
        Check(ViewObjectScenes.Get("res://SkillsTest/Vfx/Missing.tscn", Config(0)) == null, "a missing scene gives no object");
      } finally {
        SkillsView.Pool = null;
        foreach (var free in pool.Free) {
          free.Free();
        }
      }
    }

    async Task Teardown() {
      Publish(SkillEvent<EventSkillActivated>(1));
      Publish(SkillEvent<EventSkillTriggered>(0));
      Check(Objects("Pulse").Count == 1 && Objects("ShieldCast").Count == 1, "objects before the session ends");
      QuantumRunner.Default.Shutdown();
      await Frames(3);
      Check(!Views().Any() && Objects("ShieldCast").Count == 0, "the session's end removes the views and their objects");
      await Seconds(0.8);
      Check(Objects("Pulse").Count == 0, "an unattached object still frees itself");
      _level.QueueFree();
      await Frames(2);
    }

    // The event of the player's skill at an index, as a predicted frame raises it.
    unsafe T SkillEvent<T>(int index) where T : EventSkillEvent {
      var frame = Game.Frames.Verified;
      frame.Unsafe.GetPointer<Quantum.Skills>(_view.EntityRef)->TryGetSkill(frame, index, out Quantum.Skill* skill);
      var e = Create<T>();
      e.Skill = skill->Reference;
      e.Config = Config(index);
      return e;
    }

    unsafe SkillConfig Config(int index) {
      var frame = Game.Frames.Verified;
      frame.Unsafe.GetPointer<Quantum.Skills>(_view.EntityRef)->TryGetSkill(frame, index, out Quantum.Skill* skill);
      return frame.FindAsset<SkillConfig>(skill->Config);
    }

    T Create<T>() where T : EventBase {
      var e = (T)Activator.CreateInstance(typeof(T), AnyInstance, null, null, null);
      e.Game = Game;
      e.Tick = ++_tick;
      return e;
    }

    static void Publish(EventBase e) => QuantumEvent.Dispatcher.Publish(e);

    void Confirm(EventBase e) {
      var callback = (CallbackEventConfirmed)Activator.CreateInstance(typeof(CallbackEventConfirmed), AnyInstance, null, new object[] { Game }, null);
      callback.EventKey = e;
      QuantumCallback.Dispatcher.Publish(callback);
    }

    void Cancel(EventBase e) {
      var callback = (CallbackEventCanceled)Activator.CreateInstance(typeof(CallbackEventCanceled), AnyInstance, null, new object[] { Game }, null);
      callback.EventKey = e;
      QuantumCallback.Dispatcher.Publish(callback);
    }

    IEnumerable<SkillsTestPlayerView> Views() => Under<SkillsTestPlayerView>("*").Where(v => v.Manager != null);

    List<SkillViewObjectNode> Objects(string scene) => Under<SkillViewObjectNode>(scene).ToList();

    List<AuraViewObjectNode> AuraObjects(string scene) => Under<AuraViewObjectNode>(scene).ToList();

    // Godot renames a second instance under the same parent, so the scene file identifies the object.
    IEnumerable<T> Under<T>(string scene) where T : Node {
      return _level.FindChildren("*", "", true, false).OfType<T>()
        .Where(n => !n.IsQueuedForDeletion() && (scene == "*" || (n is SkillViewObjectNode s ? s.Entry?.Scene : (n as AuraViewObjectNode)?.Entry?.Scene)?.GetFile() == scene + ".tscn")
          && (n.GetParent() == _manager || scene == "*" || n.GetParent() == _view.GetParent()));
    }

    static QuantumGame Game0(QuantumEntityView view) => view.Game;

    static PlayerRef Player(QuantumEntityView view) => view.VerifiedFrame.Get<PlayerLink>(view.EntityRef).PlayerRef;

    async Task Press(Key key) {
      Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Pressed = true });
      await Seconds(0.1);
      Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Pressed = false });
    }

    async Task Frames(int count) {
      for (var i = 0; i < count; ++i) {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
      }
    }

    async Task Seconds(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    async Task<bool> Until(Func<bool> condition, double seconds) {
      var end = Time.GetTicksMsec() + seconds * 1000;
      while (!condition()) {
        if (Time.GetTicksMsec() > end) {
          return false;
        }
        await Frames(1);
      }
      return true;
    }

    void Check(bool passed, string what) {
      ++_checks;
      if (!passed) {
        ++_failures;
      }
      GD.Print($"Skills view check: {(passed ? "ok" : "FAILED")}: {what}");
    }

    sealed class Pool : IViewObjectPool<SkillViewObjectNode> {
      public readonly Stack<SkillViewObjectNode> Free = new();
      public int Created;
      public string Path;

      public SkillViewObjectNode Get(PackedScene scene, Godot.Transform3D transform, Node parent) {
        Path = scene.ResourcePath;
        if (!Free.TryPop(out var node)) {
          ++Created;
          return ViewObjectScenes.Instantiate<SkillViewObjectNode>(scene, transform, parent);
        }
        ViewObjectScenes.Attach(node, transform, parent);
        return node;
      }

      public void Return(SkillViewObjectNode viewObject) => Free.Push(viewObject);
    }
  }
}
