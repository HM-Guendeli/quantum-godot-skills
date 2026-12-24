# Riposte

A counter-strike for **140 damage** against the nearest enemy within **4 meters**.

- **Instant Cast**
- **5s Cooldown**
- **Global Cooldown**
- **Requires a Target**

## What You'll Learn

- Trigger a skill only when an enemy is in reach with the **Has Target** condition.
- Show a refused cast with a view object spawned on the **Failed** event.

## Main Assets

- `Riposte-Skill` - A `Skill Config` asset with the target check and the strike.
- `Riposte-VFX-Activated` - A prefab with the strike visual effect, spawned when the skill activates.
- `Riposte-VFX-Failed` - A prefab with the refusal visual effect, spawned when a press is refused.

## How It's Done

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **5s Cooldown** - `Cooldown` must be set to **5s**. The skill is ready again 5 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Requires a Target** - Using a `Has Target` condition in `Conditions` with a `Closest Enemy` target of `Radius` **4m**, required only on trigger. The condition queries its Skill Target, and the skill triggers only if the query finds an enemy.

5. **Damage to the nearest enemy** - Using an `Apply Effect` action on the `Activate` event with a `Damage` effect of **140** and a `Closest Enemy` target of `Radius` **4m**, the same query the condition uses.

6. **Strike and refusal visuals** - Using `Riposte-VFX-Activated` and `Riposte-VFX-Failed` in `View Objects`. The `Spawn Event` on each prefab's `Skill View Object` component picks when the view spawns it. The first uses `Activated` and plays when the skill activates. The second uses `Failed` and plays whenever a press is refused, for example when no enemy is in reach.

> **Watch out:** the condition and the strike each have their own Skill Target. Keep the `Radius` of both `Closest Enemy` targets equal, so the skill triggers only on enemies the strike can reach.

## Play With It

- Step away from every enemy and press Riposte. The press is refused, the cooldown stays ready and `Riposte-VFX-Failed` plays.
- Set `Radius` on both `Closest Enemy` targets to **10m**. Riposte now reaches enemies across the room.

## Key Takeaways

- **`Has Target` Condition** - Queries a Skill Target. The skill triggers only if the query finds a valid target.
- **`Spawn Event` Type on View Object** - Each prefab in `View Objects` has a `Skill View Object` component whose `Spawn Event` picks the skill event that spawns it, such as `Activated` when the skill activates or `Failed` when a press is refused.

---

Previous: [Firebomb](../02.01-Firebomb/Firebomb-ReadMe.md) | Next: [Dash](../02.03-Dash/Dash-ReadMe.md)
