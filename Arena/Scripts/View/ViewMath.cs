namespace SkillsArena;

using Godot;

/// <summary>The functions of Unity's <c>Mathf</c> that the Arena's views use and Godot does not have.</summary>
static class ViewMath {
  /// <summary>Moves <paramref name="current"/> towards <paramref name="target"/> as a critically damped spring, in about <paramref name="smoothTime"/> seconds.</summary>
  public static float SmoothDamp(float current, float target, ref float velocity, float smoothTime, float deltaTime) {
    if (deltaTime <= 0) {
      return current;
    }
    smoothTime = Mathf.Max(0.0001f, smoothTime);
    var omega = 2f / smoothTime;
    var x = omega * deltaTime;
    var decay = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
    var change = current - target;
    var temp = (velocity + omega * change) * deltaTime;
    velocity = (velocity - omega * temp) * decay;
    var result = target + (change + temp) * decay;
    if (target - current > 0 == result > target) {   // do not overshoot
      result = target;
      velocity = 0;
    }
    return result;
  }

  /// <summary>Where <paramref name="value"/> is between the two others, from 0 to 1.</summary>
  public static float InverseLerp01(float from, float to, float value) {
    return Mathf.IsEqualApprox(from, to) ? 0 : Mathf.Clamp((value - from) / (to - from), 0, 1);
  }
}
