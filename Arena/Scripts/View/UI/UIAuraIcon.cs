namespace SkillsArena;

using System.Collections.Generic;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>An aura on an entity. Main thread.</summary>
public unsafe partial class UIAuraIcon : Control {
  [Export] public TextureRect Icon;
  [Export] public CanvasItem Frame;
  [Export] public Label Remaining;
  [Export] public Label Stacks;
  [Export] public UITooltipTrigger Tooltip;
  [Export] public Color BuffColor = new(0.22f, 0.85f, 0.29f);
  [Export] public Color DebuffColor = new(0.93f, 0.24f, 0.2f);

  AuraConfig _config;

  /// <summary>Shows the auras of an entity that have an icon.</summary>
  /// <param name="icons">The children of <paramref name="row"/>, kept for the next call.</param>
  /// <param name="alignment">The place of the icons in the height of the row.</param>
  public static void RefreshRow(Frame frame, EntityRef entity, Container row, PackedScene prefab, List<UIAuraIcon> icons, SizeFlags alignment) {
    var count = 0;
    if (frame.Unsafe.TryGetPointer(entity, out Auras* auras)) {
      var active = frame.ResolveList(auras->Active);
      for (var i = 0; i < active.Count; ++i) {
        var aura = active[i];
        var config = frame.FindAsset<AuraConfig>(aura.Config);
        if (string.IsNullOrEmpty(config?.Icon)) {
          continue;
        }
        if (count == icons.Count) {
          var icon = prefab.Instantiate<UIAuraIcon>();
          icon.SizeFlagsVertical = alignment;
          icons.Add(icon);
          row.AddChild(icon);
        }
        icons[count].Visible = true;
        icons[count++].Refresh(config, aura.Duration > 0 ? (aura.Duration - aura.Time).AsFloat : 0, aura.Stacks);
      }
    }
    for (var i = count; i < icons.Count; ++i) {
      icons[i].Visible = false;
    }
  }

  void Refresh(AuraConfig config, float remaining, int stacks) {
    Remaining.Text = remaining > 0 ? UISkillSlot.FormatSeconds(remaining) : "";
    Stacks.Text = stacks > 1 ? stacks.ToString() : "";
    if (config == _config) {
      return;
    }
    _config = config;
    Icon.Texture = UISkillSlot.LoadIcon(config.Icon);
    Frame.SelfModulate = config.IsDebuff ? DebuffColor : BuffColor;
    Tooltip.Title = config.DisplayName ?? "";
    Tooltip.Body = config.Tooltip ?? "";
    Tooltip.Footer = config.Duration > 0 ? $"Lasts {UISkillSlot.FormatSeconds(config.Duration.AsFloat)}s" : "";
  }
}
