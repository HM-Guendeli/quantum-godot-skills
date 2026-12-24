namespace SkillsArena;

using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Plays every effect with the old particles on the left and with <c>GPUParticles3D</c> on the right, in worlds and views
/// of their own. Temporary, for the move to the GPU particles. Keys: left and right another effect, Space again,
/// A automatically on to the next, S slow motion.
/// </summary>
public partial class VfxCompare : Control {
  const string OldFolder = "res://Arena/VfxCompare/Old";
  const string Examples = "res://Arena/Examples";
  const float Interval = 5;
  const float FlightTime = 0.8f;
  const float FlightSpeed = 12;
  const float FlightStart = -8;

  [Export] public Node3D[] Worlds;
  [Export] public Label Title;

  readonly Node3D[] _projectiles = new Node3D[2];
  string[] _new;
  int _effect;
  float _time;
  bool _isAutomatic = true;

  public int Count => _new.Length;

  public override void _Ready() {
    var old = Files(OldFolder).Select(f => f.GetFile()).ToHashSet();
    _new = Files(Examples).Where(f => old.Contains(f.GetFile())).OrderBy(f => f).ToArray();
    Play(0);
  }

  public override void _UnhandledInput(InputEvent @event) {
    if (@event is not InputEventKey { Pressed: true, Echo: false } key) {
      return;
    }
    switch (key.PhysicalKeycode) {
      case Key.Right:
        _isAutomatic = false;
        Play((_effect + 1) % Count);
        break;
      case Key.Left:
        _isAutomatic = false;
        Play((_effect + Count - 1) % Count);
        break;
      case Key.Space:
        Play(_effect);
        break;
      case Key.A:
        _isAutomatic = !_isAutomatic;
        break;
      case Key.S:
        Engine.TimeScale = Engine.TimeScale < 1 ? 1 : 0.2;
        break;
    }
  }

  public override void _Process(double delta) {
    _time += (float)delta;
    if (_projectiles[0] != null) {
      for (var i = 0; i < 2; ++i) {
        _projectiles[i].Position = new Vector3(FlightStart + FlightSpeed * Mathf.Min(_time, FlightTime), 0.9f, 0);
      }
      if (_time >= FlightTime) {
        var impact = System.Array.IndexOf(_new, _new[_effect].Replace("-Flight", "-Impact"));
        for (var i = 0; i < 2; ++i) {
          foreach (var system in VfxBehaviour.Find<IVfxParticles>(_projectiles[i]).ToList()) {
            system.Release(Worlds[i], 1.5f);
          }
          if (impact >= 0) {
            Spawn(i, impact).Position = _projectiles[i].Position;
          }
          _projectiles[i].QueueFree();
          _projectiles[i] = null;
        }
      }
    }
    if (_isAutomatic && _time > Interval) {
      Play((_effect + 1) % Count);
    }
  }

  public void Play(int effect) {
    _effect = effect;
    _time = 0;
    var isFlight = _new[effect].Contains("-Flight");
    Title.Text = $"{effect + 1}/{Count} {_new[effect].GetFile().GetBaseName()}   (left/right, Space: again, A: automatic, S: slow motion)";
    for (var i = 0; i < 2; ++i) {
      _projectiles[i] = null;
      foreach (var child in Worlds[i].GetChildren()) {
        child.QueueFree();
      }
      var node = Spawn(i, effect);
      if (isFlight) {
        _projectiles[i] = node;
        node.Position = new Vector3(FlightStart, 0.9f, 0);
        node.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
      }
    }
  }

  Node3D Spawn(int side, int effect) {
    var path = side == 0 ? $"{OldFolder}/{_new[effect].GetFile()}" : _new[effect];
    var node = GD.Load<PackedScene>(path).Instantiate<Node3D>();
    Worlds[side].AddChild(node);
    return node;
  }

  static IEnumerable<string> Files(string folder) => ResourceLoader.ListDirectory(folder)
    .SelectMany(f => f.EndsWith('/') ? Files($"{folder}/{f.TrimEnd('/')}") : [$"{folder}/{f}"])
    .Where(f => f.EndsWith(".tscn"));
}
