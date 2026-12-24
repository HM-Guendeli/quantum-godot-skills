namespace SkillsArena;

using System.Collections.Generic;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// The UI over a character or dummy: health, cast and auras of everyone but the local player, and the numbers of the
/// damage and healing that the local player deals or gets. A child of the entity's node. The UI is drawn in a viewport,
/// whose texture is on a quad in the world, so walls hide it. Main thread.
/// </summary>
public unsafe partial class EntityUI : Node3D, IEntityViewListener {
  [Export] public MeshInstance3D Quad;
  [Export] public SubViewport Viewport;

  /// <summary>Of the lower edge over the entity, in meters.</summary>
  [Export] public float Height = 2.2f;
  [Export] public Control Bars;
  [Export] public UIFillBar Health;
  [Export] public Label HealthText;
  [Export] public Control CastRow;
  [Export] public TextureRect CastIcon;
  [Export] public UIFillBar CastFill;
  [Export] public Container AuraRow;
  [Export] public PackedScene AuraIconPrefab;
  [Export] public Control FloatingRoot;
  [Export] public PackedScene FloatingTextPrefab;
  [Export] public Color DamageColor = new(1, 0.1f, 0.08f);
  [Export] public Color HealColor = new(0.1f, 1, 0.2f);
  [Export] public Color DealtColor = new(1, 0.7f, 0.1f);
  [Export] public Color CanceledColor = new(0.6f, 0.6f, 0.6f);
  [Export] public Color DamageBorder;
  [Export] public Color HealBorder;
  [Export] public Color DealtBorder;

  /// <summary>Moves the numbers of the local player away from the character; y points up.</summary>
  [Export] public Vector2 ReceivedOffset = new(-80, -30);

  readonly List<UIAuraIcon> _auraIcons = new();
  readonly List<UIFloatingText> _floatingTexts = new();
  ViewContext _context;
  EntityRef _entity;

  bool IsLocal => _context != null && _entity == _context.LocalPlayerEntity;

  /// <summary>The numbers, some of them hidden.</summary>
  public IReadOnlyList<UIFloatingText> FloatingTexts => _floatingTexts;

  public override void _Ready() {
    ProcessPriority = 100;   // after the camera moved
    ((ShaderMaterial)Quad.MaterialOverride).SetShaderParameter("canvas", Viewport.GetTexture());
    Quad.Visible = false;
  }

  public void OnActivate(QuantumEntityView view, Frame frame) {
    _context = ViewContext.Find(this);
    _entity = view.EntityRef;
    view.SubscribeEvent<EventDamage>(OnDamage);
    view.SubscribeEvent<EventHeal>(OnHeal);
    view.SubscribeCallback<CallbackEventCanceled>(OnEventCanceled);
  }

  public void OnUpdateView(QuantumEntityView view) => Refresh(view.PredictedFrame);

  public void OnDeactivate(QuantumEntityView view) {
    _entity = default;
    foreach (var text in _floatingTexts) {
      text.Stop();
    }
    Quad.Visible = false;
  }

  public void OnGameChanged(QuantumEntityView view) { }

  public override void _Process(double delta) {
    if (Quad.Visible && GetViewport().GetCamera3D() is { } camera) {
      Quad.GlobalTransform = new Godot.Transform3D(camera.GlobalBasis.Orthonormalized(), GlobalPosition + Vector3.Up * Height);
    }
  }

  void Refresh(Frame frame) {
    Attributes* attributes = null;
    var isShown = frame != null && frame.Unsafe.TryGetPointer(_entity, out attributes) && attributes->IsAlive && !IsLocal;
    Bars.Visible = isShown;
    AuraRow.Visible = isShown;
    SkillCast cast = default;
    CastRow.Visible = isShown && SkillCast.TryGet(frame, _entity, out cast);
    if (isShown) {
      Health.SetProgress(attributes->MaxHealth > 0 ? (attributes->CurrentHealth / attributes->MaxHealth).AsFloat : 0);
      HealthText.Text = $"{Mathf.CeilToInt(attributes->CurrentHealth.AsFloat)} / {Mathf.CeilToInt(attributes->MaxHealth.AsFloat)}";
      UIAuraIcon.RefreshRow(frame, _entity, AuraRow, AuraIconPrefab, _auraIcons, Control.SizeFlags.ShrinkEnd);
    }
    if (CastRow.Visible) {
      CastIcon.Texture = UISkillSlot.LoadIcon(cast.Config.Icon);
      CastFill.SetProgress(cast.Progress);
    }

    var isVisible = isShown || _floatingTexts.Exists(t => t.IsPlaying);
    Quad.Visible = isVisible;
    Viewport.RenderTargetUpdateMode = isVisible ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
  }

  void OnDamage(EventDamage damage) {
    if (damage.Entity != _entity || _context == null) {
      return;
    }
    var isDealt = damage.Owner == _context.LocalPlayerEntity;
    if (!IsLocal && !isDealt) {
      return;
    }
    var amount = Mathf.RoundToInt(damage.Amount.AsFloat);
    var text = damage.Applied <= 0 ? "Immune" : IsLocal ? $"-{amount}" : $"{amount}";
    ShowText(damage, text, IsLocal ? DamageColor : DealtColor, IsLocal ? DamageBorder : DealtBorder);
  }

  void OnHeal(EventHeal heal) {
    if (heal.Entity != _entity || heal.Amount <= 0 || _context == null || !IsLocal && heal.Owner != _context.LocalPlayerEntity) {
      return;
    }
    ShowText(heal, $"+{Mathf.RoundToInt(heal.Amount.AsFloat)}", HealColor, HealBorder);
  }

  void OnEventCanceled(CallbackEventCanceled callback) {
    _floatingTexts.Find(t => t.IsPlaying && t.EventKey.Equals(callback.EventKey))?.Cancel(CanceledColor);
  }

  void ShowText(EventKey eventKey, string text, Color color, Color border) {
    var floatingText = _floatingTexts.Find(t => !t.IsPlaying);
    if (floatingText == null) {
      floatingText = FloatingTextPrefab.Instantiate<UIFloatingText>();
      _floatingTexts.Add(floatingText);
      FloatingRoot.AddChild(floatingText);
    }
    floatingText.MoveToFront();
    floatingText.Play(eventKey, text, color, border, IsLocal ? new Vector2(ReceivedOffset.X, -ReceivedOffset.Y) : Vector2.Zero);
  }
}
