namespace SkillsArena;

using System;
using System.Collections.Generic;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>The skills that can replace one of the skill bar. Main thread.</summary>
public partial class UISkillPicker : Control {
  [Export] public Control Panel;
  [Export] public Control Options;
  [Export] public Label HeaderTemplate;
  [Export] public PackedScene OptionPrefab;
  [Export] public Godot.Collections.Array<UISkillCategory> Categories = new();

  /// <summary>Of the skills that the player already has.</summary>
  [Export] public Color TakenColor = new(0.16f, 0.16f, 0.19f);
  [Export] public int Rows = 3;
  [Export] public float OptionSize = 72;
  [Export] public float Spacing = 14;
  [Export] public float CategorySpacing = 48;
  [Export] public float HeaderHeight = 34;
  [Export] public float HeaderGap = 14;
  [Export] public float Padding = 90;
  [Export] public float PaddingTop = 64;

  /// <summary>Raised with the skill to replace and the new one.</summary>
  public Action<SkillRef, AssetGuid> Picked;

  readonly List<(UISkillSlot Slot, AssetGuid Config)> _options = new();
  UISkillSlot _current;

  public bool IsOpen => Visible;

  /// <summary>The skill to replace.</summary>
  public SkillRef Skill { get; private set; }

  public override void _Ready() {
    // Next to the panel.
    GetNode<BaseButton>("Blocker").Pressed += Close;
    Visible = false;
  }

  /// <param name="equipped">The skills that the player has.</param>
  public void Open(Frame frame, SkillRef skill, AssetGuid current, HashSet<AssetGuid> equipped) {
    if (_options.Count == 0) {
      Build(frame);
    }
    Skill = skill;
    _current = null;
    foreach (var (slot, config) in _options) {
      var isCurrent = config == current;
      var isTaken = !isCurrent && equipped.Contains(config);
      slot.Icon.SelfModulate = isTaken ? TakenColor : Colors.White;
      slot.Clicked = isCurrent ? Close : isTaken ? null : () => Pick(config);
      if (isCurrent) {
        _current = slot;
      }
    }
    Visible = true;
  }

  public void Close() {
    Skill = SkillRef.None;
    Visible = false;
  }

  public override void _Process(double delta) {
    if (Visible) {
      foreach (var (slot, _) in _options) {
        slot.RefreshEditPulse(slot == _current);
      }
    }
  }

  /// <summary>The option with a skill, or null.</summary>
  public UISkillSlot FindOption(AssetGuid config) => _options.Find(o => o.Config == config).Slot;

  void Pick(AssetGuid config) {
    var skill = Skill;
    Close();
    Picked?.Invoke(skill, config);
  }

  /// <summary>A grid for each category, side by side.</summary>
  void Build(Frame frame) {
    int Columns(UISkillCategory category) => Mathf.Max(1, Mathf.CeilToInt(category.Skills.Count / (float)Rows));
    var step = OptionSize + Spacing;
    var width = -CategorySpacing;
    foreach (var category in Categories) {
      width += Columns(category) * step - Spacing + CategorySpacing;
    }
    var size = new Vector2(width, HeaderHeight + HeaderGap + Rows * step - Spacing);
    var center = Panel.Position + Panel.Size / 2;
    Panel.Size = size + new Vector2(Padding * 2, Padding + PaddingTop);
    Panel.Position = center - Panel.Size / 2;
    Options.Size = size;
    Options.Position = (Panel.Size - size) / 2 - new Vector2(0, (Padding - PaddingTop) / 2);

    var left = 0f;
    foreach (var category in Categories) {
      var columns = Columns(category);
      var rows = Mathf.Max(1, Mathf.CeilToInt(category.Skills.Count / (float)columns));
      var categoryWidth = columns * step - Spacing;
      var headerWidth = Mathf.Max(categoryWidth, 160);
      var header = (Label)HeaderTemplate.Duplicate();
      header.Text = category.Name;
      header.Visible = true;
      Options.AddChild(header);
      header.SetAnchorsPreset(LayoutPreset.TopLeft);
      header.Size = new Vector2(headerWidth, HeaderHeight);
      header.Position = new Vector2(left + (categoryWidth - headerWidth) / 2, 0);

      for (var i = 0; i < category.Skills.Count; ++i) {
        var config = frame.FindAsset<SkillConfig>(new AssetGuid(category.Skills[i].Guid));
        var slot = OptionPrefab.Instantiate<UISkillSlot>();
        Options.AddChild(slot);
        var scale = OptionSize / slot.CustomMinimumSize.X;
        slot.Scale = new Vector2(scale, scale);
        slot.Position = new Vector2(left + i / rows * step, HeaderHeight + HeaderGap + i % rows * step);
        slot.Setup(config, "");
        _options.Add((slot, config.Guid));
      }
      left += categoryWidth + CategorySpacing;
    }
  }
}
