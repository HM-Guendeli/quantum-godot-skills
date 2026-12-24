# Slash

A quick swing that hits every enemy in a **120°** cone up to **3 meters** in front of you, for **70 damage**.

- **Instant Cast**
- **1s Cooldown**
- **Global Cooldown**

## What You'll Learn

- Configure a skill using **Skill Config**.
- Use **Skill Action**, **Skill Effect** and **Skill Target** to build the skill's logic.

## Main Assets

- `Slash-Skill` - A `Skill Config` asset with the skill configuration.
- `Slash-VFX-Activated` - A prefab with the swing visual effect, spawned when the skill activates.

## How It's Done

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **1s Cooldown** - `Cooldown` must be set to **1s**. The skill is ready again one second after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **Global Cooldown**, a **0.5s** lockout shared by every skill that uses it. It prevents a player from firing several skills at the same time.

4. **Damage** - Using an `Apply Effect` action with `Phase` set to `Activate` and a `Damage` effect with `Amount` **70** as its `Effect`. Every enemy hit takes 70 damage the moment the skill activates.

5. **Target selection** - Using an `Enemies In Cone` target with `Distance` **3m** and `Angle` **120°** as the action's `Target`. It picks living enemies only, and `Ignore Self` leaves out the caster.

6. **Swing visual** - Using `Slash-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates.

## Play With It

- Set `Angle` on the `Enemies In Cone` target to **360°**. Slash now hits all around you.
- Set `Amount` on the `Damage` effect to **140**. Slash now hits twice as hard.

## Key Takeaways

- **Skill Config** - The asset that holds a skill's timing, conditions, actions and visuals.
- **Skill Action** - Defines what happens and when. Every action receives all of the skill's callbacks, Trigger, Activate, Tick and Deactivate, so it can act at any point of the skill's cycle.
- **Skill Effect** - Defines what happens, decoupled from any skill run so auras, zones, and projectiles can trigger it too.
- **Skill Target** - Defines who it happens to.

---

Next: [Mend](../01.02-Mend/Mend-ReadMe.md)
