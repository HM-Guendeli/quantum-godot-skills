namespace SkillsArena;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// Casts every skill of the examples in <c>Arena/Scenes/Arena.tscn</c>, in front of a dummy, and checks that each effect of
/// its lesson appears: those of the skill, of its auras, and of the projectiles and zones it spawns.
/// <code>godot --headless --path . res://Arena/Checks/SkillVfxCheck.tscn</code>
/// The exit code is 0 when everything passed. <c>-- --only=&lt;text&gt;</c> casts only the skills with this text in their
/// path. With a window, <c>--shots=&lt;folder&gt;</c> saves pictures of each cast.
/// </summary>
public partial class SkillVfxCheck : Node {
  const string Examples = "res://Arena/Examples";
  /// <summary>In front of the middle dummy.</summary>
  static readonly Vector3 Stand = new(0, 0, 4.5f);
  static readonly Vector3 Enemy = new(0, 0, 8);
  /// <summary>The top of the floor's tiles, for the models and the simulation.</summary>
  const float FloorHeight = 0.05f;
  static readonly float[] ShotTimes = { 0.1f, 0.35f, 0.8f, 1.6f };

  readonly HashSet<string> _seen = new();
  int _errors;
  string _shotFolder;
  ViewContext _context;

  Vector3 Position => _context.LocalPlayerTransform.GlobalPosition;

  public override async void _Ready() {
    _shotFolder = Argument("--shots=");
    GetTree().NodeAdded += node => {
      if (node.SceneFilePath.Contains("-VFX", StringComparison.Ordinal)) {
        _seen.Add(node.SceneFilePath.GetFile().GetBaseName());
      }
    };
    try {
      await Play(Argument("--only=") ?? "");
    } catch (Exception e) {
      Check(false, e.ToString());
    }
    GD.Print($"SkillVfxCheck: {_errors} errors");
    GetTree().Quit(_errors == 0 ? 0 : 1);
  }

  async Task Play(string only) {
    var level = GD.Load<PackedScene>(Starter.Scenes.Games["arena"]).Instantiate<Node3D>();
    var menu = level.GetNode<Starter.GameMenu>("GameMenu");
    menu.TakeOverSessionStart();
    AddChild(level);
    menu.StartOffline();
    _context = ViewContext.Find(this);
    Check(await Until(() => _context.LocalPlayerView != null, 15), "the player has a character");
    _context.PlayerInput.LookSensitivity = default;
    await Wait(0.5f);
    Check(_seen.IsSupersetOf(new[] { "LavaVent-VFX", "HealingFont-VFX-Pool" }), "the level's zones have their effects");

    foreach (var ground in VfxBehaviour.Find<VfxGround>(level)) {
      var surface = ground.GetParent<Node3D>().GlobalPosition.Y;
      Check(surface > FloorHeight, $"{ground.GetParent().GetParent().GetParent()?.Name}/{ground.GetParent().Name} is above the floor: {surface}");
    }

    if (only == "HealingFont") {
      Check(await WalkTo(new Vector3(10, 0, 0)), $"it walks to the font: {Position}");
      Check(await Until(() => _seen.Contains("HealingFont-VFX-Heal"), 5), "the font shows that it heals");
      await Shots("HealingFont");
      return;
    }
    Check(await WalkTo(Stand), $"it walks to the dummy: {Position}");
    var skills = Files(Examples).Where(f => f.EndsWith("-Skill.tres", StringComparison.Ordinal) && f.Contains(only, StringComparison.Ordinal)).ToList();
    Check(skills.Count > 0, $"{skills.Count} skills");
    foreach (var path in skills) {
      await Cast(path);
    }
  }

  async Task Cast(string path) {
    var name = path.GetFile().Replace("-Skill.tres", "");
    var config = _context.PredictedFrame.FindAsset<SkillConfig>(new AssetGuid(GD.Load(path).Get("Guid").AsInt64()));
    if (name == "Cleanse") {
      Poison();
    }
    _seen.Clear();
    if (config.IsStance) {
      // The character always has one of the two: go to the other one and back.
      foreach (var stance in ArenaActions.Stances.Concat(ArenaActions.Stances)) {
        Press(stance);
        await Wait(0.2f);
        Release(stance);
        await Wait(1.2f);
      }
      await Shots(name);
    } else {
      await Learn(config);
      var start = Position;
      if (!config.AutoActivate) {
        Check(await Until(() => IsReady(config), 25), $"{name} is ready");
        _context.Game.AddCommand(new ActivateSkillCommand { Skill = Find(config), Position = GodotSpace.ToQuantum(Enemy) });
      }
      if (config.ActivationTime > 0) {
        await Until(() => !SkillCast.TryGet(_context.PredictedFrame, _context.LocalPlayerEntity, out var cast) || cast.Remaining <= 0, 0.3f);
        await Wait(config.ActivationTime.AsFloat - 0.3f);
      }
      await Shots(name);
      if (config.Duration < 0 && !config.AutoActivate) {
        _context.Game.AddCommand(new DeactivateSkillCommand { Skill = Find(config) });
      }
      if (start.DistanceTo(Position) > 0.5f) {
        await WalkTo(Stand);
      }
    }
    var expected = Files(path.GetBaseDir()).Where(f => f.EndsWith(".tscn", StringComparison.Ordinal) && f.Contains("-VFX", StringComparison.Ordinal))
      .Select(f => f.GetFile().GetBaseName()).Where(f => !f.EndsWith("-Failed", StringComparison.Ordinal)).ToList();
    if (config.IsStance) {
      expected.RemoveAll(f => !f.StartsWith(name, StringComparison.Ordinal));
    }
    await Until(() => expected.All(_seen.Contains), 5);
    var missing = expected.Where(f => !_seen.Contains(f)).ToList();
    Check(missing.Count == 0, $"{name} shows {string.Join(", ", expected)}" + (missing.Count == 0 ? "" : $"; missing: {string.Join(", ", missing)}"));
  }

  async Task Learn(SkillConfig config) {
    if (!Find(config).IsValid) {
      _context.Game.AddCommand(new ReplaceSkillCommand { Skill = FirstSkill(), Config = config });
      Check(await Until(() => Find(config).IsValid, 1), $"the character gets {config.Path.GetFile()}");
    }
  }

  /// <summary>Cleanse needs Blight, which only a player's own skill brings: puts it on the character in the simulation.</summary>
  void Poison() {
    // Safe only offline, where the verified frame is this machine's alone.
    var frame = _context.Game.Frames.Verified;
    var player = _context.LocalPlayerEntity;
    var blight = new AssetRef<AuraConfig>(new AssetGuid(GD.Load($"{Examples}/03-Auras/03.03-Blight/Blight-Aura.tres").Get("Guid").AsInt64()));
    // The simulation keeps this to itself: only skills add auras.
    typeof(AddAuraEffect).GetMethod("Process", BindingFlags.Instance | BindingFlags.NonPublic)!
      .Invoke(new AddAuraEffect { Config = blight }, new object[] { frame, (SourceRef)player, new List<TargetRef> { player } });
  }

  SkillRef Find(SkillConfig config) {
    var frame = _context.PredictedFrame;
    foreach (var skill in frame.ResolveList(frame.Get<Quantum.Skills>(_context.LocalPlayerEntity).Active)) {
      if (skill.Config.Id == config.Guid) {
        return skill.Reference;
      }
    }
    return default;
  }

  SkillRef FirstSkill() {
    var frame = _context.PredictedFrame;
    var active = frame.ResolveList(frame.Get<Quantum.Skills>(_context.LocalPlayerEntity).Active);
    return active[PlayerInput.FindSkillIndex(active, 0, isStance: false)].Reference;
  }

  unsafe bool IsReady(SkillConfig config) {
    var frame = _context.PredictedFrame;
    return frame.Unsafe.GetPointer<Quantum.Skills>(_context.LocalPlayerEntity)->CanActivateSkill(frame, Find(config), true) == SkillResult.Success;
  }

  /// <summary>Walks straight to a point, like a gamepad's stick.</summary>
  async Task<bool> WalkTo(Vector3 target) {
    bool IsThere() => (target - Position).Slide(Vector3.Up).Length() < 0.3f;
    var arrived = await Until(() => {
      var direction = (target - Position).Slide(Vector3.Up).Normalized();
      var right = _context.PlayerCamera.GlobalBasis.X.Slide(Vector3.Up).Normalized().Dot(direction);
      var forward = -_context.PlayerCamera.GlobalBasis.Z.Slide(Vector3.Up).Normalized().Dot(direction);
      Press(ArenaActions.MoveRight, right);
      Press(ArenaActions.MoveLeft, -right);
      Press(ArenaActions.MoveForward, forward);
      Press(ArenaActions.MoveBack, -forward);
      return IsThere();
    }, 8);
    foreach (var action in new[] { ArenaActions.MoveRight, ArenaActions.MoveLeft, ArenaActions.MoveForward, ArenaActions.MoveBack }) {
      Release(action);
    }
    await Wait(0.3f);
    return arrived;
  }

  async Task Shots(string name) {
    var time = 0f;
    foreach (var shot in ShotTimes) {
      await Wait(shot - time);
      time = shot;
      if (_shotFolder != null) {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_shotFolder}/{name}-{shot:0.00}.png");
      }
    }
  }

  static IEnumerable<string> Files(string folder) => ResourceLoader.ListDirectory(folder)
    .SelectMany(f => f.EndsWith('/') ? Files($"{folder}/{f.TrimEnd('/')}") : new[] { $"{folder}/{f}" });

  static string Argument(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name, StringComparison.Ordinal))?[name.Length..];

  static void Press(StringName action, float strength = 1) => Godot.Input.ParseInputEvent(
    new InputEventAction { Action = action, Pressed = strength > 0.12f, Strength = Mathf.Max(strength, 0) });

  static void Release(StringName action) => Press(action, 0);

  async Task Wait(float seconds) {
    if (seconds > 0) {
      await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }
  }

  async Task<bool> Until(Func<bool> condition, float seconds) {
    var end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
    while (!condition()) {
      if (Time.GetTicksMsec() > end) {
        return false;
      }
      await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    return true;
  }

  void Check(bool passed, string what) {
    GD.Print($"{(passed ? "ok    " : "FAILED")} {what}");
    _errors += passed ? 0 : 1;
  }
}
