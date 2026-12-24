# Dash

A burst of speed: **+6** movement speed for **1 second**.

- **Instant Cast**
- **Lasts 1s**
- **8s Cooldown**
- **Ignores Global Cooldown**
- **Sets a 0.2s Global Cooldown**

## What You'll Learn

- Use a skill during the Global Cooldown by disabling **Use Global Cooldown**.
- Start a Global Cooldown by hand with the **Set Global Cooldown** action.

## Main Assets

- `Dash-Skill` - A `Skill Config` asset with the speed boost and the Global Cooldown it sets.
- `Dash-VFX-Activated` - A prefab with the dash visual effect, spawned when the skill activates.

## How It's Done

1. **Instant Cast** - `Activation Time` must be set to **0s**. The skill activates on the frame you trigger it.

2. **Lasts 1s** - `Duration` must be set to **1s**. The skill stays active for that long, then deactivates.

3. **8s Cooldown** - `Cooldown` must be set to **8s**. The skill is ready again 8 seconds after it activates.

4. **Ignores Global Cooldown** - `Use Global Cooldown` must be disabled. The skill is usable while the Global Cooldown runs.

5. **Sets a 0.2s Global Cooldown** - Using a `Set Global Cooldown` action on the `Activate` event with `Default` disabled and `Cooldown` **0.2s**. It prevents a player from chaining the dash straight into an attack, and `Keep Higher` keeps any longer Global Cooldown that is already running.

6. **+6 speed while active** - Using an `Apply Effect` action on the `Activate` event with a `Modify Speed` effect of **+6**, and a second one on the `Deactivate` event with **-6**, both with a `Self Entity` target. Normal speed returns when the skill deactivates.

7. **Dash visual** - Using `Dash-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates.

> **Watch out:** with `Keep Higher` disabled on the `Set Global Cooldown` action, a dash cuts a longer Global Cooldown short, and every skill waiting on it fires early.

## Play With It

- Set `Duration` on `Dash-Skill` to **0.3s**. The dash becomes a short burst.
- Set `Cooldown` on the `Set Global Cooldown` action to **2s**. After a dash, every skill on the Global Cooldown waits two seconds.

## Key Takeaways

- **`Use Global Cooldown`** - Uses the general Global Cooldown logic implemented in the Skills addon core: triggering the skill starts the default Global Cooldown, **0.5s** in this sample, and the next skill trigger must wait until the Global Cooldown is over. For more advanced Global Cooldown handling, disable it and use Skill Actions and Skill Effects instead, such as the `Set Global Cooldown` action in this skill.
- **`Set Global Cooldown` Action** - Starts the Global Cooldown by hand, with the default length or a custom one.

---

Previous: [Riposte](../02.02-Riposte/Riposte-ReadMe.md) | Next: [Blink](../02.04-Blink/Blink-ReadMe.md)
