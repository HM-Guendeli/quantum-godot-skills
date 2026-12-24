namespace SkillsArena;

using System.Globalization;
using Godot;
using Quantum;
using Quantum.Addons.Skills;

/// <summary>
/// The skill that the local player winds up or channels, and how it ended. The end is shown when a verified frame
/// confirms it, so a prediction that was wrong does not show a success. Main thread.
/// </summary>
[Tool]
public unsafe partial class UICastBar : UISliced {
  enum CastState { Hidden, Casting, Pending, Succeeded, Failed }

  [Export] public UIFillBar Fill;
  [Export] public TextureRect Icon;
  [Export] public Label Label;
  [Export] public Label Remaining;
  [Export] public Texture2D SuccessSprite;
  [Export] public Texture2D FailureSprite;
  [Export] public Color SkillNameColor = new(0.02745098f, 0.20392157f, 0.27058825f);
  [Export] public Color FailureTextColor = new(0.27058825f, 0.06666667f, 0.05490196f);
  [Export] public float ResultTime = 0.3f;

  /// <summary>How long the bar waits for the confirmation.</summary>
  [Export] public float PendingTime = 1;
  [Export] public float FadeTime = 0.4f;

  SkillsView _skillsView;
  Texture2D _castSprite;
  CastState _state;
  SkillRef _skill;
  bool _isChannel;
  bool _hasVerifiedEnd;
  float _stateTime;
  float _progress;

  bool IsWaiting => _state is CastState.Casting or CastState.Pending;

  public override void _ExitTree() {
    Subscribe(null);
  }

  /// <param name="skillsView">The view of the player's skills, or null.</param>
  public void Refresh(Frame frame, EntityRef player, bool isAlive, SkillsView skillsView) {
    _castSprite ??= Fill.Texture;
    Subscribe(skillsView);
    if (isAlive && SkillCast.TryGet(frame, player, out var cast)) {
      ShowCast(frame, cast);
    } else if (_state == CastState.Casting) {
      if (_hasVerifiedEnd) {
        ShowSuccess();
      } else {
        SetState(CastState.Pending);
      }
    }
    UpdateFade();
  }

  void ShowCast(Frame frame, SkillCast cast) {
    var isChannel = frame.Unsafe.TryGetPointer(cast.Skill.Owner, out Skills* skills)
      && skills->TryGetSkill(frame, cast.Skill, out Skill* skill) && skill->State == ESkillState.Active;
    if (_state != CastState.Casting || cast.Skill != _skill || isChannel != _isChannel) {
      SetState(CastState.Casting);
      _hasVerifiedEnd = false;
    }
    _skill = cast.Skill;
    _isChannel = isChannel;
    _progress = cast.Progress;

    Fill.Texture = _castSprite;
    Fill.SetProgress(cast.Progress);
    Icon.Texture = UISkillSlot.LoadIcon(cast.Config.Icon);
    SetLabel(cast.Config.DisplayName, SkillNameColor);
    Remaining.Text = cast.Remaining >= 0 ? (Mathf.CeilToInt(cast.Remaining * 10) / 10f).ToString("0.0", CultureInfo.InvariantCulture) + "s" : "";
  }

  void ShowSuccess() {
    SetState(CastState.Succeeded);
    Fill.Texture = SuccessSprite;
    Fill.SetProgress(1);
    Remaining.Text = "";
  }

  void ShowFailure(string text) {
    SetState(CastState.Failed);
    Fill.Texture = FailureSprite;
    Fill.SetProgress(_progress);
    SetLabel(text, FailureTextColor);
    Remaining.Text = "";
  }

  void EndVerified() {
    if (_state == CastState.Pending) {
      ShowSuccess();
    } else {
      _hasVerifiedEnd = true;
    }
  }

  void SetLabel(string text, Color color) {
    Label.Text = text;
    Label.AddThemeColorOverride("font_color", color);
  }

  void SetState(CastState state) {
    _state = state;
    _stateTime = 0;
  }

  void UpdateFade() {
    _stateTime += (float)GetProcessDeltaTime();
    var holdTime = _state switch {
      CastState.Casting => float.MaxValue,
      CastState.Pending => PendingTime,
      _ => ResultTime,
    };
    if (_stateTime >= holdTime + FadeTime) {
      _state = CastState.Hidden;
    }
    Visible = _state != CastState.Hidden;
    Modulate = new Color(1, 1, 1, 1 - Mathf.Clamp((_stateTime - holdTime) / FadeTime, 0, 1));
  }

  void Subscribe(SkillsView skillsView) {
    if (skillsView == _skillsView) {
      return;
    }
    if (_skillsView != null) {
      _skillsView.SkillTriggered -= OnTriggered;
      _skillsView.SkillActivated -= OnActivated;
      _skillsView.SkillDeactivated -= OnDeactivated;
      _skillsView.SkillInterrupted -= OnInterrupted;
    }
    SetState(CastState.Hidden);
    _skillsView = skillsView;
    if (_skillsView != null) {
      _skillsView.SkillTriggered += OnTriggered;
      _skillsView.SkillActivated += OnActivated;
      _skillsView.SkillDeactivated += OnDeactivated;
      _skillsView.SkillInterrupted += OnInterrupted;
    }
  }

  void OnTriggered(EventKey key, EEventPhase phase, SkillRef skill, SkillConfig config) {
    if (phase == EEventPhase.Canceled && IsWaiting && skill == _skill) {
      ShowFailure("Failed");
    }
  }

  void OnActivated(EventKey key, EEventPhase phase, SkillRef skill, SkillConfig config) {
    if (phase == EEventPhase.Verified && !_isChannel && IsWaiting && skill == _skill) {
      EndVerified();
    }
  }

  void OnDeactivated(EventKey key, EEventPhase phase, SkillRef skill, SkillConfig config) {
    if (phase == EEventPhase.Verified && _isChannel && IsWaiting && skill == _skill) {
      EndVerified();
    }
  }

  void OnInterrupted(EventKey key, EEventPhase phase, SkillRef skill, SkillConfig config, SkillResult result) {
    if (phase == EEventPhase.Verified && IsWaiting && skill == _skill) {
      ShowFailure((int)result switch {
        SkillResult.Canceled => "Canceled",
        SkillResult.Interrupted => "Interrupted",
        _ => "Failed",
      });
    }
  }
}
