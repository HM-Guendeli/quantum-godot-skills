# Guard

Brace yourself and become **invincible** for **3 seconds**.

- **0.5s Cast Time**
- **Lasts 3s**
- **15s Cooldown**
- **Global Cooldown**
- **Blocks Other Primary Skills**

## What You'll Learn

- Give a skill a cast time and a duration with **Activation Time** and **Duration**.
- React to the **Activate** and **Deactivate** skill events to turn invincibility on and off.

## Main Assets

- `Guard-Skill` - A `Skill Config` asset with the cast time, the duration and the two actions that switch invincibility on and off.
- `Guard-VFX-Triggered` - A prefab with the brace visual effect, spawned when the skill triggers.
- `Guard-VFX-Activated` - A prefab with the shield visual effect, shown while the skill is active.

## How It's Done

1. **0.5s Cast Time** - `Activation Time` must be set to **0.5s**. The skill activates half a second after you trigger it.

2. **Lasts 3s** - `Duration` must be set to **3s**. The skill stays active for three seconds, then deactivates on its own.

3. **15s Cooldown** - `Cooldown` must be set to **15s**. The skill is ready again 15 seconds after it activates.

4. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

5. **Blocks Other Primary Skills** - `Enable Groups` must be switched on first, which shows the group fields. Then `Group` must be set to `Primary`. While a skill from a group is casting or active, another skill from the same group cannot be activated, so the other Primary skills stay blocked until the skill deactivates.

6. **Invincible while active** - Using an `Apply Effect` action on the `Activate` event with a `Set Invincibility` effect whose `Is Invincible` is enabled, and a second one on the `Deactivate` event whose `Is Invincible` is disabled, both with a `Self Entity` target. The Deactivate phase runs whether the duration runs out or something interrupts the skill.

7. **Brace and shield visuals** - Using `Guard-VFX-Triggered` and `Guard-VFX-Activated` in `View Objects`. The first plays during the cast, the second while the skill is active.

> **Watch out:** the skill itself must undo what it did. Every change made on the `Activate` event needs its opposite on the `Deactivate` event.

## Play With It

- Set `Duration` on `Guard-Skill` to **10s**. Guard now lasts ten seconds, and your Primary skills stay blocked for as long.
- Press **Esc** during the 0.5s cast. The skill is interrupted before it activates.

## Key Takeaways

- **`Activation Time`** - The cast time between triggering a skill and its activation.
- **`Duration`** - How long a skill stays active before it deactivates on its own.
- **`Activate` and `Deactivate` Events** - The two moments a lasting skill uses to turn a state on and off.
- **Group** - While a skill from a group is casting or active, another skill from the same group cannot be activated. The addon stores the group as a plain `int`, with 0 meaning no group. The sample's `ESkillGroup` enum, marked with the `[SkillGroupEnum]` attribute, makes the inspector show named groups such as `Primary` and `Stance`.

---

Previous: [Mend](../01.02-Mend/Mend-ReadMe.md) | Next: [Firebomb](../../02-Skills/02.01-Firebomb/Firebomb-ReadMe.md)
