namespace SkillsArena;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Plays every effect of the lessons on an empty floor, without a simulation, and checks that its particles, clips and
/// materials work and that it ends as it should.
/// <code>godot --headless --path . res://Arena/Checks/VfxCheck.tscn</code>
/// The exit code is 0 when everything passed. With a window, <c>-- --shots=&lt;folder&gt;</c> saves pictures of each
/// effect at several times side by side; <c>--only=&lt;text&gt;</c> picks the effects whose path contains the text.
/// </summary>
public partial class VfxCheck : Node3D {
  const string Root = "res://Arena/Examples";
  const float Watched = 2.4f;
  static readonly float[] ShotTimes = { 0.05f, 0.15f, 0.3f, 0.5f, 0.8f, 1.3f };

  [Export] public Camera3D Camera;
  [Export] public Node3D Stage;

  int _errors;
  int _systems;
  string _shotFolder;

  public override async void _Ready() {
    var arguments = OS.GetCmdlineUserArgs();
    string Argument(string name) => arguments.FirstOrDefault(a => a.StartsWith(name, StringComparison.Ordinal))?[name.Length..];
    _shotFolder = Argument("--shots=");
    var only = Argument("--only=") ?? "";
    var paths = Scenes(Root).Where(p => p.Contains(only, StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList();
    try {
      if (_shotFolder != null) {
        foreach (var path in paths) {
          await Shoot(path);
        }
      } else {
        // All at once: they do not touch each other.
        await Task.WhenAll(paths.Select(Check));
      }
    } catch (Exception e) {
      Expect(false, e.ToString());
    }
    GD.Print($"VfxCheck: {paths.Count} effects, {_systems} particle systems, {_errors} errors");
    GetTree().Quit(_errors == 0 ? 0 : 1);
  }

  static IEnumerable<string> Scenes(string folder) =>
    DirAccess.GetDirectoriesAt(folder).SelectMany(d => Scenes($"{folder}/{d}"))
      .Concat(DirAccess.GetFilesAt(folder).Where(f => f.Contains("-VFX") && f.EndsWith(".tscn", StringComparison.Ordinal)).Select(f => $"{folder}/{f}"));

  async Task Check(string path) {
    var name = path.GetFile().GetBaseName();
    var effect = ResourceLoader.Load<PackedScene>(path).Instantiate<Node3D>();
    var isMoving = name.EndsWith("-Flight", StringComparison.Ordinal);
    var systems = VfxBehaviour.Find<VfxParticles>(effect).ToList();
    var emitted = new Dictionary<VfxParticles, int>();
    var destroys = VfxBehaviour.Find<VfxDestroyAfter>(effect).FirstOrDefault(d => d.GetParent() == effect);
    _systems += systems.Count;
    foreach (var mesh in VfxBehaviour.Find<MeshInstance3D>(effect)) {
      Expect(mesh.Mesh != null && mesh.MaterialOverride != null, $"{name}: {mesh.Name} has a mesh and a material");
    }
    foreach (var system in systems) {
      Expect(system.Material != null || system.TrailMaterial != null, $"{name}: {system.Name} has a material");
    }
    foreach (var animation in VfxBehaviour.Find<VfxAnimation>(effect)) {
      CheckTracks(name, animation);
    }
    Stage.AddChild(effect);
    var time = 0f;
    while (time < Watched && IsInstanceValid(effect)) {
      foreach (var system in systems.Where(IsInstanceValid)) {
        emitted[system] = Math.Max(emitted.GetValueOrDefault(system), system.PeakCount);
      }
      if (isMoving) {
        effect.Position = new Vector3(0, 1, time * 12);
      }
      time += (float)await Frame();
    }
    foreach (var (system, count) in emitted) {
      Expect(count > 0, $"{name}: every particle system emits");
    }
    if (destroys == null) {
      Expect(IsInstanceValid(effect), $"{name}: it stays");
      if (IsInstanceValid(effect)) {
        effect.QueueFree();
      }
      return;
    }
    while (time < 6 && IsInstanceValid(effect)) {
      time += (float)await Frame();
    }
    Expect(!IsInstanceValid(effect), $"{name}: it frees itself");
  }

  // Each track must reach a property, or the clip silently does nothing.
  void CheckTracks(string name, VfxAnimation player) {
    var clip = player.GetAnimation(player.Clip);
    var root = player.GetParent();
    for (int i = 0, count = clip.GetTrackCount(); i < count; ++i) {
      var path = clip.TrackGetPath(i);
      var node = root.GetNodeOrNull(path.GetConcatenatedNames().ToString());
      if (node == null) {
        Expect(false, $"{name}: {path} has a node");
        continue;
      }
      var value = node.GetIndexed(path.GetConcatenatedSubNames().ToString());
      Expect(value.VariantType is Variant.Type.Float or Variant.Type.Bool, $"{name}: {path} has a value");
    }
  }

  async Task Shoot(string path) {
    var name = path.GetFile().GetBaseName();
    var effect = ResourceLoader.Load<PackedScene>(path).Instantiate<Node3D>();
    var isMoving = name.EndsWith("-Flight", StringComparison.Ordinal);
    // Projectiles fly, and hit, a meter above the ground.
    effect.Position = isMoving || name.EndsWith("-Impact", StringComparison.Ordinal) ? Vector3.Up : effect.Position;
    Stage.AddChild(effect);
    var time = 0f;
    Image sheet = null;
    for (var i = 0; i < ShotTimes.Length; ++i) {
      while (time < ShotTimes[i]) {
        time += (float)await Frame();
        if (isMoving && IsInstanceValid(effect)) {
          effect.Position = new Vector3(0, 1, (time - 0.5f) * 6);
        }
      }
      await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
      var image = GetViewport().GetTexture().GetImage();
      image.Convert(Image.Format.Rgb8);
      sheet ??= Image.CreateEmpty(image.GetWidth() * 3, image.GetHeight() * 2, false, Image.Format.Rgb8);
      sheet.BlitRect(image, new Rect2I(Vector2I.Zero, image.GetSize()), new Vector2I(i % 3 * image.GetWidth(), i / 3 * image.GetHeight()));
    }
    sheet.SavePng($"{_shotFolder}/{name}.png");
    if (IsInstanceValid(effect)) {
      effect.Free();
    }
  }

  async Task<double> Frame() {
    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    return GetProcessDeltaTime();
  }

  void Expect(bool condition, string what) {
    if (!condition) {
      ++_errors;
      GD.PushError($"failed: {what}");
    }
  }
}
