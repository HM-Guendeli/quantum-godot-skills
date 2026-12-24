namespace SkillsArena;

using System.Collections.Generic;
using Godot;
using Quantum;

/// <summary>Portrait, name, health, energy and auras of the local player. Main thread.</summary>
public unsafe partial class UIPlayerFrame : Control {
  [Export] public TextureRect Avatar;
  [Export] public Label Nickname;
  [Export] public UIFillBar Health;
  [Export] public Label HealthText;
  [Export] public Control EnergyRow;
  [Export] public UIFillBar Energy;
  [Export] public Label EnergyText;
  [Export] public Container AuraRow;
  [Export] public PackedScene AuraIconPrefab;

  readonly List<UIAuraIcon> _auraIcons = new();

  public void Refresh(Frame frame, ViewContext context, bool isAlive) {
    Avatar.Texture = context.LocalPlayerView?.Avatar;
    Nickname.Text = frame.GetPlayerData(context.LocalPlayer)?.PlayerNickname ?? "";
    if (frame.Unsafe.TryGetPointer(context.LocalPlayerEntity, out Attributes* attributes)) {
      var health = Mathf.CeilToInt(attributes->CurrentHealth.AsFloat);
      var maxHealth = Mathf.CeilToInt(attributes->MaxHealth.AsFloat);
      Health.SetProgress(maxHealth > 0 ? (float)health / maxHealth : 0);
      HealthText.Text = $"{health} / {maxHealth}";

      EnergyRow.Visible = attributes->MaxEnergy > 0;
      if (EnergyRow.Visible) {
        Energy.SetProgress((float)attributes->CurrentEnergy / attributes->MaxEnergy);
        EnergyText.Text = $"{attributes->CurrentEnergy} / {attributes->MaxEnergy}";
      }
    }
    AuraRow.Visible = isAlive;
    if (isAlive) {
      UIAuraIcon.RefreshRow(frame, context.LocalPlayerEntity, AuraRow, AuraIconPrefab, _auraIcons, SizeFlags.ShrinkBegin);
    }
  }
}
