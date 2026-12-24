# Flame Lance

A channelled beam. After a **0.4s** cast it burns a **6 meter** line for **3 seconds**, dealing **160 damage** every **0.5 seconds** at a cost of **30 energy** per tick.

- **0.4s Cast Time**
- **3s Channel**
- **15s Cooldown**
- **Global Cooldown**

## What You'll Learn

- Keep checking a **Skill Condition** while the skill casts or runs.
- Repeat damage down a line on the **Tick** event.

## Main Assets

- `FlameLance-Skill` - A `Skill Config` asset with the channel timing, the two conditions and the two per-tick actions.
- `FlameLance-VFX-Triggered` - A prefab with the wind-up visual effect, spawned when the skill triggers.
- `FlameLance-VFX-Activated` - A prefab with the beam visual effect, shown while the skill is active.
- `FlameLance-VFX-Deactivated` - A prefab with the closing visual effect, spawned when the skill deactivates.

## How It's Done

1. **0.4s Cast Time** - `Activation Time` must be set to **0.4s**. The skill activates 0.4 seconds after you trigger it.

2. **3s Channel** - `Duration` must be set to **3s**, and with `Enable Ticking` switched on, `Tick Interval` to **0.5s**. The skill stays active for three seconds and ticks every half second.

3. **15s Cooldown** - `Cooldown` must be set to **15s**. The skill is ready again 15 seconds after it activates.

4. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

5. **Energy cost every tick** - Using an `Apply Effect` action on the `Tick` event with a `Modify Energy` effect of **-30** and a `Self Entity` target.

6. **Damage down the line** - Using another `Apply Effect` action on the `Tick` event with a `Damage` effect of **160** and an `Enemies In Line` target of `Distance` **6m**, raised to chest height by an `Offset` of **1.1m** on Y. The line is searched on every tick, so it hits whoever stands in the beam at that moment.

7. **Stand still to cast** - Using an `Is Stationary` condition with `Max Speed` **0.1**, required on trigger and while activating. Moving refuses the press, and moving during the cast interrupts it.

8. **Stops when energy runs out** - Using a `Has Energy` condition of **30**, required on trigger, on activate and while active. While active it is checked every frame, so the beam deactivates by itself once your energy drops below 30.

9. **Blocks Other Primary Skills** - `Enable Groups` must be switched on, then `Group` set to `Primary`. While a skill from a group is casting or active, another skill from the same group cannot be activated, so the other Primary skills stay blocked until the skill deactivates.

10. **Wind-up, beam and closing visuals** - Using `FlameLance-VFX-Triggered`, `FlameLance-VFX-Activated` and `FlameLance-VFX-Deactivated` in `View Objects`, one for each moment of the skill.

> **Watch out:** an `Enemies In Line` target starts at the caster's origin, which for a player is at the feet, on the ground. With its `Offset` Y at **0m**, the beam only grazes the bottom of other players and hits nobody.

## Play With It

- Enable `Required While Active` on the `Is Stationary` condition. Moving now breaks the beam as well.
- Set `Duration` on `FlameLance-Skill` to **6s**. The beam burns twice as long, for as long as your energy lasts.

## Key Takeaways

- **Skill Condition Phases** - `Required On Trigger`, `Required On Activate`, `Required While Activating` and `Required While Active` choose when a condition is checked.
- **Interruption** - A condition that fails while the skill casts or runs deactivates the skill immediately.
- **`Tick` Event** - Runs the skill's `Tick` actions at every tick while the skill is active.

---

Previous: [Fury Stance](../02.06-FuryStance/FuryStance-ReadMe.md) | Next: [Volley](../02.08-Volley/Volley-ReadMe.md)
