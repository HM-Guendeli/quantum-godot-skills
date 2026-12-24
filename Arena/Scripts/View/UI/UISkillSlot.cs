namespace SkillsArena;

using System;
using System.Globalization;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>A skill in the skill bar or an option of the <see cref="UISkillPicker"/>. Main thread.</summary>
public unsafe partial class UISkillSlot : Control {
  [Export] public TextureRect Icon;
  [Export] public UIRadialFill Cooldown;
  [Export] public Label CooldownText;

  /// <summary>The line that turns while a charge comes back.</summary>
  [Export] public Control RechargeEdge;
  [Export] public Control ChargesBadge;
  [Export] public Label Charges;
  [Export] public Label Key;
  [Export] public Control KeyBadge;
  [Export] public UITooltipTrigger Tooltip;
  [Export] public CanvasItem Highlight;
  [Export] public CanvasItem Pulse;
  [Export] public CanvasItem Ready;

  /// <summary>Covers the icon during the global cooldown.</summary>
  [Export] public UIRadialFill Dim;
  [Export] public CanvasItem FlashFrame;
  [Export] public float FlashDuration = 0.35f;
  [Export] public float ReadyDuration = 0.6f;
  [Export] public float PulseSpeed = 5;
  [Export] public float PulseAlpha = 0.8f;
  [Export] public float FlashAlpha = 0.75f;
  [Export] public float EditPulseSpeed = 7;
  [Export] public float EditPulseMin = 0.1f;
  [Export] public Color UnavailableColor = new(0.4f, 0.4f, 0.45f);

  /// <summary>Raised by a click or a touch.</summary>
  public Action Clicked;

  SkillConfig _config;
  float _flash;
  float _ready;
  bool _wasWaiting;

  static float Now => Time.GetTicksMsec() / 1000f;

  /// <summary>Shows a skill.</summary>
  /// <param name="key">The name of its key, or an empty text.</param>
  public void Setup(SkillConfig config, string key) {
    Key.Text = key;
    KeyBadge.Visible = !string.IsNullOrEmpty(key);
    if (config == _config) {
      return;
    }
    _config = config;
    Icon.Texture = LoadIcon(config?.Icon);
    if (config != null) {
      Tooltip.Title = config.DisplayName ?? "";
      Tooltip.Body = config.Tooltip ?? "";
      Tooltip.Footer = $"Cooldown {FormatSeconds(config.Cooldown.AsFloat)}s"
        + (config.MaxCharges > 0 ? $"  ·  {config.MaxCharges} charges, {FormatSeconds(config.RechargeTime.AsFloat)}s recharge" : "")
        + (config.ActivationTime > 0 ? $"  ·  {FormatSeconds(config.ActivationTime.AsFloat)}s cast" : "");
    }
  }

  public override void _GuiInput(InputEvent @event) {
    // The first finger is a mouse, too.
    if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } or InputEventScreenTouch { Pressed: true, Index: > 0 }) {
      Clicked?.Invoke();
      AcceptEvent();
    }
  }

  /// <summary>Shows the state of the skill.</summary>
  /// <param name="globalProgress">The part of the global cooldown that remains.</param>
  /// <param name="isEditing">Whether the player picks another skill for this slot.</param>
  public void Refresh(Skill* skill, bool isOnGlobalCooldown, float globalProgress, bool isAvailable, bool isEditing) {
    Icon.SelfModulate = isAvailable ? Colors.White : UnavailableColor;

    var hasCharges = skill->MaxCharges > 0;
    var hasNoCharges = hasCharges && skill->Charges <= 0;
    var isRecharging = hasCharges && skill->Charges < skill->MaxCharges && skill->RechargeTime > 0;
    var isCoolingDown = skill->RemainingCooldown > 0;
    var remaining = 0f;
    var fill = 0f;
    if (isCoolingDown) {
      remaining = skill->RemainingCooldown.AsFloat;
      fill = 1 - skill->CooldownProgress.AsFloat;
    } else if (hasNoCharges) {
      remaining = (skill->RechargeTime - skill->ChargeTime).AsFloat;
      fill = 1 - skill->ChargeProgress.AsFloat;
    }
    Cooldown.Amount = fill;
    Cooldown.Visible = fill > 0;
    CooldownText.Text = remaining > 0 ? FormatSeconds(remaining) : "";

    RechargeEdge.Visible = isRecharging && !hasNoCharges && !isCoolingDown;
    if (RechargeEdge.Visible) {
      RechargeEdge.Rotation = (skill->ChargeProgress.AsFloat - 1) * Mathf.Tau;
    }
    ChargesBadge.Visible = hasCharges;
    Charges.Text = hasCharges ? skill->Charges.ToString() : "";

    var isActive = skill->State == ESkillState.Active;
    Highlight.Visible = isActive;
    if (isEditing) {
      RefreshEditPulse(true);
    } else {
      Pulse.Visible = isActive;
      SetAlpha(Pulse, PulseAlpha * (0.65f + 0.35f * Mathf.Sin(Now * PulseSpeed)));
    }

    Dim.Visible = isOnGlobalCooldown && skill->UseGlobalCooldown && !isCoolingDown;
    Dim.Amount = Dim.Visible ? globalProgress : 0;

    var isWaiting = isCoolingDown || hasNoCharges;
    if (_wasWaiting && !isWaiting) {
      _ready = ReadyDuration;
    }
    _wasWaiting = isWaiting;

    var deltaTime = (float)GetProcessDeltaTime();
    _flash = Mathf.Max(0, _flash - deltaTime);
    _ready = Mathf.Max(0, _ready - deltaTime);
    SetAlpha(FlashFrame, FlashAlpha * _flash / FlashDuration);
    SetAlpha(Ready, _ready / ReadyDuration);
  }

  public void RefreshEditPulse(bool isEditing) {
    Pulse.Visible = isEditing;
    if (isEditing) {
      SetAlpha(Pulse, Mathf.Lerp(EditPulseMin, 1, 0.5f + 0.5f * Mathf.Sin(Now * EditPulseSpeed)));
    }
  }

  /// <summary>Shows that the skill cannot be used.</summary>
  public void Flash() {
    _flash = FlashDuration;
  }

  public static string FormatSeconds(float seconds) =>
    seconds >= 10 ? Mathf.CeilToInt(seconds).ToString(CultureInfo.InvariantCulture) : seconds.ToString("0.0", CultureInfo.InvariantCulture);

  /// <summary>The icon of a skill or an aura, or null.</summary>
  public static Texture2D LoadIcon(string path) => string.IsNullOrEmpty(path) ? null : GD.Load<Texture2D>(path);

  static void SetAlpha(CanvasItem item, float alpha) {
    item.SelfModulate = item.SelfModulate with { A = Mathf.Clamp(alpha, 0, 1) };
  }
}
