namespace SkillsArena;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Quantum;

/// <summary>
/// Plays <c>Arena/Scenes/Arena.tscn</c> as the main menu opens it and checks the level: the model of every prop fills its
/// Quantum colliders (Unity's importer mirrors models, Godot's does not), the game menu starts a session, and the player
/// spawns, stands on the floor and is stopped by a wall. The <c>ArenaTests</c> play the baked map in the simulation.
/// <code>godot --headless --path . res://Arena/Checks/ArenaLevelCheck.tscn</code>
/// The exit code is 0 when everything passed. With a window, <c>-- --shots=&lt;folder&gt;</c> saves pictures.
/// </summary>
public partial class ArenaLevelCheck : Node {
  /// <summary>The largest gap between a collider and its model's bounds: Unity's boxes were drawn around the meshes.</summary>
  const float Tolerance = 0.06f;
  /// <summary>The same for capsules, which are round: the keg is 10 cm narrower than Unity's capsule around it.</summary>
  const float CapsuleTolerance = 0.11f;

  int _errors;
  int _shots;
  string _shotFolder;

  public override async void _Ready() {
    const string shotArgument = "--shots=";
    _shotFolder = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(shotArgument, StringComparison.Ordinal))?[shotArgument.Length..];
    try {
      await CheckLevel();
    } catch (Exception e) {
      Check(false, e.ToString());
    }
    GD.Print($"ArenaLevelCheck: {_errors} errors");
    GetTree().Quit(_errors == 0 ? 0 : 1);
  }

  async Task CheckLevel() {
    var level = GD.Load<PackedScene>(Starter.Scenes.Games["arena"]).Instantiate<Node3D>();
    var menu = level.GetNode<Starter.GameMenu>("GameMenu");
    menu.TakeOverSessionStart();
    AddChild(level);
    CheckModels(level);
    await Wait(0.5f);
    var context = ViewContext.Find(this);
    Check(QuantumRunner.Default == null && context.LocalPlayerView == null, "the level waits for its menu");

    menu.StartOffline();
    Check(await Until(() => context.LocalPlayerView != null, 15), "the menu starts a session with a character");
    context.PlayerInput.LookSensitivity = default;
    await Wait(1.5f);
    Vector3 Position() => context.LocalPlayerTransform.GlobalPosition;
    Check(Mathf.Abs(Position().Y) < 0.1f, $"the character stands on the floor: {Position()}");
    var spawn = level.GetNode("SpawnPoints").GetChildren().Cast<Node3D>().Min(p => p.GlobalPosition.DistanceTo(Position()));
    Check(spawn < 0.5f, $"it is at a spawn point ({spawn} m)");
    await Shot("spawn");

    // Backwards, away from the center, until the wall.
    Press(ArenaActions.MoveBack);
    await Wait(4);
    Release(ArenaActions.MoveBack);
    var stopped = Position();
    Check(Mathf.Max(Mathf.Abs(stopped.X), Mathf.Abs(stopped.Z)) is > 10 and < 15.6f && Mathf.Abs(stopped.Y) < 0.6f, $"the walls stop it: {stopped}");
    await Shot("wall");
    if (_shotFolder != null) {
      var camera = new Camera3D { Fov = 60, Far = 200 };
      AddChild(camera);
      foreach (var (name, from, to) in new[] {
        ("overview", new Vector3(0, 26, -30), new Vector3(0, 0, -2)), ("corner", new Vector3(-6, 5, 2), new Vector3(-15, 1, 14)),
        ("sky", new Vector3(0, 2, -10), new Vector3(0, 5, 10)), ("sun", new Vector3(0, 2, 0), new Vector3(3.2f, 9.6f, -5.5f)) }) {
        camera.LookAtFromPosition(from, to);
        camera.MakeCurrent();
        await Wait(0.3f);
        camera.MakeCurrent();
        await Shot(name);
      }
    }
  }

  /// <summary>Compares the bounds of each prop's model with those of its shapes, in the prop's own space.</summary>
  void CheckModels(Node3D level) {
    var seen = new HashSet<string>();
    foreach (var body in level.FindChildren("*", "StaticBody3D", true, false).Cast<StaticBody3D>()) {
      if (body.GetNodeOrNull<Node3D>("Model") is not { } model || !seen.Add(body.SceneFilePath)) {
        continue;
      }
      var visual = Points(body, model.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Select(m => ((Node3D)m, m.Mesh.GetFaces())));
      var shapes = body.GetChildren().OfType<CollisionShape3D>().ToList();
      var solid = Points(body, shapes.Select(s => ((Node3D)s, Corners(s.Shape))));
      var (low, high) = (visual.Position - solid.Position, visual.End - solid.End);
      var gap = Mathf.Max(Largest(low), Largest(high));
      Check(gap < (shapes[0].Shape is CapsuleShape3D ? CapsuleTolerance : Tolerance), $"{body.SceneFilePath.GetFile()}: model {visual} and colliders {solid} differ by {gap}");
      if (shapes.Any(s => s.Shape is ConcavePolygonShape3D)) {
        // The same mesh: every corner of the collider is a corner of the model.
        var corners = model.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()
          .SelectMany(m => m.Mesh.GetFaces().Select(v => Rounded(ToBody(body, m) * v))).ToHashSet();
        var points = ((ConcavePolygonShape3D)shapes.Single().Shape).Data;
        var off = points.Count(p => !Near(corners, p));
        Check(off == 0, $"{body.SceneFilePath.GetFile()}: {off} of {points.Length} collider corners are not in the model");
      }
    }
    Check(seen.Count == 20, $"{seen.Count} kinds of props with colliders");
  }

  static Vector3I Rounded(Vector3 v) => (Vector3I)(v * 200).Round();

  static bool Near(HashSet<Vector3I> corners, Vector3 point) {
    var center = Rounded(point);
    for (var i = 0; i < 27; ++i) {
      if (corners.Contains(center + new Vector3I(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1))) {
        return true;
      }
    }
    return false;
  }

  static float Largest(Vector3 v) => v.Abs()[(int)v.Abs().MaxAxisIndex()];

  static Godot.Transform3D ToBody(Node3D body, Node3D node) => body.GlobalTransform.AffineInverse() * node.GlobalTransform;

  static Aabb Points(Node3D body, IEnumerable<(Node3D Node, Vector3[] Points)> parts) {
    var points = parts.SelectMany(p => p.Points.Select(v => ToBody(body, p.Node) * v)).ToList();
    return points.Aggregate(new Aabb(points[0], Vector3.Zero), (box, point) => box.Expand(point));
  }

  static Vector3[] Corners(Godot.Shape3D shape) {
    var half = shape switch {
      BoxShape3D box => box.Size / 2,
      CapsuleShape3D capsule => new Vector3(capsule.Radius, capsule.Height / 2, capsule.Radius),
      _ => Vector3.Zero,
    };
    return shape is ConcavePolygonShape3D mesh ? mesh.Data
      : Enumerable.Range(0, 8).Select(i => half * new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)).ToArray();
  }

  void Check(bool passed, string what) {
    GD.Print($"{(passed ? "ok    " : "FAILED")} {what}");
    _errors += passed ? 0 : 1;
  }

  async Task Wait(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

  async Task<bool> Until(Func<bool> condition, float seconds) {
    for (var end = Time.GetTicksMsec() + seconds * 1000; Time.GetTicksMsec() < end;) {
      if (condition()) {
        return true;
      }
      await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    return condition();
  }

  static void Press(StringName action) => Godot.Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
  static void Release(StringName action) => Godot.Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });

  async Task Shot(string name) {
    if (_shotFolder != null) {
      await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
      GetViewport().GetTexture().GetImage().SavePng($"{_shotFolder}/{++_shots:00}-{name}.png");
    }
  }
}
