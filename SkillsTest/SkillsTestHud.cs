namespace SkillsTest {
  using System.Collections.Generic;
  using Godot;
  using Photon.Realtime;
  using Quantum;
  using Quantum.Addons.Skills;

  /// <summary>
  /// The level's text: the controls, how many events reached each <see cref="EEventPhase"/>, and the last events. With
  /// <c>--skills-test-lag=&lt;ms&gt;</c> (after <c>--</c>) it turns on Photon's network simulation for the online
  /// session, with that lag in each direction. Main thread.
  /// </summary>
  public partial class SkillsTestHud : Label {
    /// <summary>The user argument of the simulated lag in milliseconds, each way.</summary>
    const string LagArgument = "--skills-test-lag=";

    const int MaxLines = 14;

    readonly Queue<string> _lines = new();
    readonly int[] _phases = new int[3];
    int _lag;

    /// <summary>The number of events that reached <paramref name="phase"/>.</summary>
    public int Count(EEventPhase phase) => _phases[(int)phase];

    public override void _Ready() {
      foreach (var argument in OS.GetCmdlineUserArgs()) {
        if (argument.StartsWith(LagArgument) && (!int.TryParse(argument[LagArgument.Length..], out _lag) || _lag < 0)) {
          _lag = 0;
          GD.PushError($"{argument}: not a time in milliseconds.");
        }
      }
      Write();
    }

    public override void _Process(double delta) {
      if (_lag > 0 && QuantumRunner.Default?.NetworkClient is { } client && !client.RealtimePeer.IsSimulationEnabled) {
        var settings = client.RealtimePeer.NetworkSimulationSettings;
        settings.IncomingLag = _lag;
        settings.OutgoingLag = _lag;
        client.RealtimePeer.IsSimulationEnabled = true;
        GD.Print($"Skills test: simulating {_lag} ms lag each way.");
      }
    }

    /// <summary>Counts and shows one event of a view, and prints it.</summary>
    public void Add(EntityRef entity, string name, EEventPhase phase) {
      ++_phases[(int)phase];
      var line = $"{entity} {name} {phase}";
      GD.Print($"Skills test: {line}");
      _lines.Enqueue(line);
      if (_lines.Count > MaxLines) {
        _lines.Dequeue();
      }
      Write();
    }

    void Write() {
      Text = "Player 1: WASD move, F shield, G pulse (silences players nearby)\n"
        + "Player 2 (offline): arrows move, K shield, L pulse\n"
        + $"Predicted {Count(EEventPhase.Predicted)}   Verified {Count(EEventPhase.Verified)}   Canceled {Count(EEventPhase.Canceled)}\n\n"
        + string.Join('\n', _lines);
    }
  }
}
