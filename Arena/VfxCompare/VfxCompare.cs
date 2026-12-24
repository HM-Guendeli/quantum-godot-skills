namespace SkillsArena;

using System.Linq;
using Godot;

/// <summary>
/// Plays an effect with the old particles on the left and with <c>GPUParticles3D</c> on the right, in worlds and views of
/// their own. Temporary, for the trial of the GPU particles. Keys: 1 to 3 an effect, Space again, S slow motion.
/// </summary>
public partial class VfxCompare : Control {
  static readonly string[] Names = ["Slash", "Fireball", "BattleTrance"];
  const float Interval = 5;
  const float FlightTime = 0.8f;
  const float FlightSpeed = 12;
  const float FlightStart = -8;

  [Export] public Node3D[] Worlds;
  [Export] public Label Title;
  [Export] public PackedScene[] Old;   // Slash, Fireball flight, Fireball impact, BattleTrance
  [Export] public PackedScene[] New;

  readonly Node3D[] _projectiles = new Node3D[2];
  int _effect;
  float _time;

  public override void _Ready() => Play(0);

  public override void _UnhandledInput(InputEvent @event) {
    if (@event is not InputEventKey { Pressed: true, Echo: false } key) {
      return;
    }
    if (key.PhysicalKeycode is >= Key.Key1 and <= Key.Key3) {
      Play((int)(key.PhysicalKeycode - Key.Key1));
    } else if (key.PhysicalKeycode == Key.Space) {
      Play(_effect);
    } else if (key.PhysicalKeycode == Key.S) {
      Engine.TimeScale = Engine.TimeScale < 1 ? 1 : 0.2;
    }
  }

  public override void _Process(double delta) {
    _time += (float)delta;
    if (_effect == 1 && _projectiles[0] != null) {
      for (var i = 0; i < 2; ++i) {
        _projectiles[i].Position = new Vector3(FlightStart + FlightSpeed * Mathf.Min(_time, FlightTime), 0.9f, 0);
      }
      if (_time >= FlightTime) {
        for (var i = 0; i < 2; ++i) {
          foreach (var system in VfxBehaviour.Find<IVfxParticles>(_projectiles[i]).ToList()) {
            system.Release(Worlds[i], 1.5f);
          }
          Spawn(i, 2).Position = _projectiles[i].Position;
          _projectiles[i].QueueFree();
          _projectiles[i] = null;
        }
      }
    }
    if (_time > Interval) {
      Play((_effect + 1) % Names.Length);
    }
  }

  public void Play(int effect) {
    _effect = effect;
    _time = 0;
    Title.Text = $"{Names[effect]}   (1-3: effect, Space: again, S: slow motion)";
    for (var i = 0; i < 2; ++i) {
      _projectiles[i] = null;
      foreach (var child in Worlds[i].GetChildren()) {
        child.QueueFree();
      }
      var node = Spawn(i, effect == 0 ? 0 : effect == 1 ? 1 : 3);
      if (effect == 1) {
        _projectiles[i] = node;
        node.Position = new Vector3(FlightStart, 0.9f, 0);
        node.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
      }
    }
  }

  Node3D Spawn(int side, int scene) {
    var node = (side == 0 ? Old : New)[scene].Instantiate<Node3D>();
    Worlds[side].AddChild(node);
    return node;
  }
}
