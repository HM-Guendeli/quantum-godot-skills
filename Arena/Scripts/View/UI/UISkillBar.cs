namespace SkillsArena;

using System;
using System.Collections.Generic;
using Godot;
using Photon.Deterministic;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>The skills and stances of the local player. A slot has the number that <see cref="PlayerInput"/> uses. Main thread.</summary>
public unsafe partial class UISkillBar : Control {
  [Export] public Control SkillRow;
  [Export] public Control StanceRow;
  [Export] public PackedScene SkillSlotPrefab;
  [Export] public PackedScene StanceSlotPrefab;

  /// <summary>Raised with the slot.</summary>
  public Action<int> SkillClicked;
  public Action<int> StanceClicked;

  readonly List<UISkillSlot> _skillSlots = new();
  readonly List<UISkillSlot> _stanceSlots = new();
  readonly List<int> _skills = new();     // indices in Skills.Active, by slot
  readonly List<int> _stances = new();
  FP _globalPeak;
  FP _globalLast;

  public int SkillCount => _skills.Count;

  /// <summary>The slots, some of them hidden.</summary>
  public IReadOnlyList<UISkillSlot> SkillSlots => _skillSlots;
  public IReadOnlyList<UISkillSlot> StanceSlots => _stanceSlots;

  public int GetSkillIndex(int slot) => slot >= 0 && slot < _skills.Count ? _skills[slot] : -1;

  /// <summary>The slot of a skill, -1 if it has none.</summary>
  public int FindSlot(Frame frame, SkillRef skill) {
    if (!frame.Unsafe.TryGetPointer(skill.Owner, out Skills* skills)) {
      return -1;
    }
    var active = frame.ResolveList(skills->Active);
    return _skills.FindIndex(i => i < active.Count && active[i].Reference.Equals(skill));
  }

  public void Flash(int slot) {
    if (slot >= 0 && slot < _skillSlots.Count) {
      _skillSlots[slot].Flash();
    }
  }

  /// <param name="editedSkill">The skill that the player replaces, or none.</param>
  public void Refresh(Frame frame, EntityRef player, PlayerInput input, bool isAlive, bool showStances, SkillRef editedSkill) {
    SkillRow.Visible = isAlive;
    StanceRow.Visible = isAlive && showStances;
    if (!isAlive || !frame.Unsafe.TryGetPointer(player, out Skills* skills)) {
      return;
    }
    var globalCooldown = skills->GlobalCooldown;
    if (globalCooldown > _globalLast) {
      _globalPeak = globalCooldown;
    }
    _globalLast = globalCooldown;
    var globalProgress = _globalPeak > 0 ? (globalCooldown / _globalPeak).AsFloat : 0;

    var active = frame.ResolveList(skills->Active);
    _skills.Clear();
    _stances.Clear();
    for (var i = 0; i < active.Count; ++i) {
      var skill = active[i];
      if (!skill.IsDestroyed) {
        (skill.IsStance ? _stances : _skills).Add(i);
      }
    }
    Fill(_skillSlots, _skills.Count, SkillSlotPrefab, SkillRow, slot => SkillClicked?.Invoke(slot));
    Fill(_stanceSlots, _stances.Count, StanceSlotPrefab, StanceRow, slot => StanceClicked?.Invoke(slot));

    for (var i = 0; i < _skills.Count; ++i) {
      var skill = active.GetPointer(_skills[i]);
      _skillSlots[i].Setup(frame.FindAsset<SkillConfig>(skill->Config), input.GetSkillLabel(i));
      _skillSlots[i].Refresh(skill, globalCooldown > 0, globalProgress, IsAvailable(frame, player, skills, _skills[i]), editedSkill == skill->Reference);
    }
    for (var i = 0; i < _stances.Count; ++i) {
      var skill = active.GetPointer(_stances[i]);
      _stanceSlots[i].Setup(frame.FindAsset<SkillConfig>(skill->Config), input.GetStanceLabel(i));
      _stanceSlots[i].Refresh(skill, false, 0, IsAvailable(frame, player, skills, _stances[i]), false);
    }
  }

  static void Fill(List<UISkillSlot> slots, int count, PackedScene prefab, Control row, Action<int> clicked) {
    while (slots.Count < count) {
      var slot = prefab.Instantiate<UISkillSlot>();
      var number = slots.Count;
      slot.Clicked = () => clicked(number);
      slots.Add(slot);
      row.AddChild(slot);
    }
    for (var i = 0; i < slots.Count; ++i) {
      slots[i].Visible = i < count;
    }
  }

  /// <summary>Whether something other than a cooldown keeps the player from using the skill.</summary>
  static bool IsAvailable(Frame frame, EntityRef player, Skills* skills, int skillIndex) {
    var result = skills->CanActivateSkill(frame, skillIndex, isPreviewQuery: true);
    if ((int)result is SkillResult.OnCooldown or SkillResult.NoCharges or SkillResult.OnGlobalCooldown or SkillResult.BlockedByGroup
        && skills->TryGetSkill(frame, skillIndex, out Skill* skill)) {
      result = skill->CanActivate(frame, player, checkGlobalCooldown: false, checkSkillCooldown: false, checkSkillCharges: false, isPreviewQuery: true);
    }
    return (int)result is SkillResult.Success or SkillResult.NotReady or SkillResult.NoCharges or SkillResult.OnCooldown
      or SkillResult.OnGlobalCooldown or SkillResult.OutOfRange;
  }
}
