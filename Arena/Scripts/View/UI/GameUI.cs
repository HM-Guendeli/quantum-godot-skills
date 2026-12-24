namespace SkillsArena;

using System;
using System.Collections.Generic;
using Godot;
using Quantum;
using Quantum.Addons.Skills;
using Starter;

/// <summary>The HUD of the local player. Hidden while there is no character or the menu is open. Main thread.</summary>
public unsafe partial class GameUI : CanvasLayer {
  [Export] public Control Root;
  [Export] public UIPlayerFrame PlayerFrame;
  [Export] public UISkillBar SkillBar;
  [Export] public UICastBar CastBar;
  [Export] public UIHitIndicator HitIndicator;
  [Export] public UISkillManagement SkillManagement;
  [Export] public UISkillPicker SkillPicker;
  [Export] public UIControls Controls;
  [Export] public Label Message;
  [Export] public float MessageDuration = 1.6f;
  [Export] public Control Respawn;
  [Export] public Label RespawnText;
  [Export] public UITouchControls TouchControls;

  /// <summary>Behind the open menu.</summary>
  [Export] public UIBlur MenuBlur;

  readonly HashSet<AssetGuid> _equipped = new();
  readonly List<IDisposable> _subscriptions = new();
  ViewContext _context;
  GameMenu _menu;
  float _messageTime;
  // A held key fails in every tick: only the first failure since the press is reported. One bit for each slot.
  int _pressed;
  int _reported;

  public override void _Ready() {
    _context = ViewContext.Find(this);
    _menu = GetTree().GetFirstNodeInGroup(GameMenu.Group) as GameMenu;
    _subscriptions.Add(QuantumEvent.SubscribeManual<EventSkillTriggered>(OnSkillTriggered));
    _subscriptions.Add(QuantumEvent.SubscribeManual<EventSkillFailed>(OnSkillFailed));
    _subscriptions.Add(QuantumEvent.SubscribeManual<EventDamage>(OnDamage));
    _context.PlayerAiming.Failed += ShowFailure;
    _context.PlayerAiming.OutOfRange += () => ShowMessage("Out of range");
    TouchControls.Bind(_context.PlayerInput);
    SkillBar.SkillClicked = OnSkillClicked;
    SkillBar.StanceClicked = _context.PlayerInput.RequestStance;
    SkillPicker.Picked = (skill, config) => _context.Game.AddCommand(new ReplaceSkillCommand { Skill = skill, Config = new AssetRef<SkillConfig>(config) });
    // The prefab's text is transparent. SelfModulate fades it here, together with its outline.
    Message.AddThemeColorOverride("font_color", Message.GetThemeColor("font_color") with { A = 1 });
    Message.SelfModulate = Colors.Transparent;
    Root.Visible = false;
  }

  public override void _ExitTree() {
    _subscriptions.ForEach(s => s.Dispose());
    _subscriptions.Clear();
  }

  public void ShowMessage(string text) {
    Message.Text = text;
    _messageTime = MessageDuration;
  }

  public void ShowFailure(SkillRef skill, SkillResult result, SkillConfig config) {
    if (FailureText(result, config) is { } text) {
      ShowMessage(text);
      SkillBar.Flash(FindSlot(skill));
    }
  }

  public override void _Process(double delta) {
    var deltaTime = (float)delta;
    var frame = _context.PredictedFrame;
    var player = _context.LocalPlayerEntity;
    MenuBlur.Step(_menu is { IsOpen: true }, SkillManagement.BlurFadeDuration, deltaTime);
    if (_menu is { IsOpen: true } || frame == null || !frame.Exists(player)) {
      Root.Visible = false;
      SkillManagement.Hide(deltaTime);
      return;
    }
    Root.Visible = true;
    TrackPresses();

    var input = _context.PlayerInput;
    var isAlive = !frame.Unsafe.TryGetPointer(player, out Attributes* attributes) || attributes->IsAlive;
    PlayerFrame.Refresh(frame, _context, isAlive);
    SkillBar.Refresh(frame, player, input, isAlive, !SkillManagement.IsEditing, SkillPicker.Skill);
    CastBar.Refresh(frame, player, isAlive, _context.LocalPlayerSkills);
    Respawn.Visible = !isAlive;
    if (!isAlive && frame.Unsafe.TryGetPointer(player, out AutoRespawn* respawn)) {
      RespawnText.Text = $"Respawning in {Mathf.CeilToInt(Mathf.Max(0, (respawn->Delay - respawn->ElapsedTime).AsFloat))}";
    }
    TouchControls.Visible = isAlive && input.IsTouch;
    Controls.Refresh(input);
    SkillManagement.Refresh(_context.LocalPlayerTransform, isAlive, SkillPicker.IsOpen);
    if (SkillPicker.IsOpen && !SkillManagement.IsEditing) {
      SkillPicker.Close();
    }
    _messageTime -= deltaTime;
    Message.SelfModulate = new Color(1, 1, 1, Mathf.Clamp(_messageTime / 0.4f, 0, 1));
  }

  void TrackPresses() {
    for (var i = 0; i < SkillBar.SkillCount && i < 32; ++i) {
      var bit = 1 << i;
      if (!_context.PlayerInput.IsSkillPressed(i)) {
        _pressed &= ~bit;
      } else if ((_pressed & bit) == 0) {
        _pressed |= bit;
        _reported &= ~bit;
      }
    }
  }

  void OnSkillTriggered(EventSkillTriggered triggered) {
    var slot = FindSlot(triggered.Skill);
    if (slot >= 0) {
      _reported |= 1 << slot;
    }
  }

  void OnSkillFailed(EventSkillFailed failed) {
    var slot = FindSlot(failed.Skill);
    if (slot >= 0 && (_reported & 1 << slot) == 0 && FailureText(failed.Result, failed.Config) is { } text) {
      _reported |= 1 << slot;
      ShowMessage(text);
      SkillBar.Flash(slot);
    }
  }

  void OnDamage(EventDamage damage) {
    if (damage.Entity == _context.LocalPlayerEntity && damage.Applied > 0 && _context.PredictedFrame is { } frame
        && frame.TryGet(damage.Entity, out Attributes attributes) && attributes.MaxHealth > 0) {
      HitIndicator.Show((damage.Applied / attributes.MaxHealth).AsFloat);
    }
  }

  int FindSlot(SkillRef skill) {
    if (_context.PredictedFrame is not { } frame || skill.Owner != _context.LocalPlayerEntity) {
      return -1;
    }
    var slot = SkillBar.FindSlot(frame, skill);
    return slot < 32 ? slot : -1;
  }

  void OnSkillClicked(int slot) {
    if (SkillManagement.IsEditing) {
      OpenPicker(SkillBar.GetSkillIndex(slot));
      return;
    }
    _reported &= ~(1 << slot);
    _context.PlayerInput.RequestSkill(slot);
  }

  void OpenPicker(int skillIndex) {
    var frame = _context.PredictedFrame;
    if (frame == null || !frame.Unsafe.TryGetPointer(_context.LocalPlayerEntity, out Skills* skills)
        || !skills->TryGetSkill(frame, skillIndex, out Skill* skill)) {
      return;
    }
    _equipped.Clear();
    foreach (var other in frame.ResolveList(skills->Active)) {
      _equipped.Add(other.Config.Id);
    }
    SkillPicker.Open(frame, skill->Reference, skill->Config.Id, _equipped);
  }

  static string FailureText(SkillResult result, SkillConfig config) {
    var skill = config?.DisplayName ?? "Skill";
    return (int)result switch {
      SkillResult.NotReady when config is { IsPassive: true } => $"{skill} already active (Passive)",
      SkillResult.OnCooldown or SkillResult.NotReady => $"{skill} not ready",
      SkillResult.NoCharges => $"{skill} has no charges",
      SkillResult.InsufficientEnergy => $"Not enough energy for {skill}",
      SkillResult.NotStationary => $"Stand still to cast {skill}",
      SkillResult.OutOfRange => "Out of range",
      SkillResult.NoTargets => $"No target in range for {skill}",
      SkillResult.BlockedByGroup => $"{skill} is blocked by another skill",
      SkillResult.MissingRequiredAura or SkillResult.MissingRequiredSkill => $"{skill} requirement not met",
      _ => null,
    };
  }
}
