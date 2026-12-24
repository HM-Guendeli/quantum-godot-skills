# Battle Trance

Finish all your cooldowns at once. If `Execute-Skill` is in your kit, it strikes first.

- **Instant Cast**
- **45s Cooldown**
- **Ignores Global Cooldown**

## What You'll Learn

- Activate another skill with the **Activate Skill** action.
- Finish cooldowns with the **Finish Skill Cooldowns** effect and set one with the **Set Skill Cooldown** action.

## Main Assets

- `BattleTrance-Skill` - A `Skill Config` asset with the forced cast, two cooldown finishes and its own cooldown.
- `BattleTrance-VFX-Activated` - A prefab with the trance visual effect, spawned when the skill activates.

## How It's Done

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **45s Cooldown** - `Cooldown` must be set to **45s**. Step 7 puts it back after the finishes below.

3. **Ignores Global Cooldown** - `Use Global Cooldown` must be disabled. The skill is usable while the Global Cooldown runs.

4. **Finishes all cooldowns** - Using an `Apply Effect` action with a `Finish Skill Cooldowns` effect (`Finish Global Cooldown` enabled) and a `Self Entity` target. Every cooldown of the player and the Global Cooldown finish at once.

5. **Casts Execute** - Using an `Activate Skill` action pointed at `Execute-Skill`. Execute activates as if the player had pressed it, with its own conditions and cooldown. If the player lacks Execute, the action simply moves on.

6. **Execute ready again** - Using a second `Finish Skill Cooldowns` effect, with `Finish Global Cooldown` disabled. It clears the cooldown Execute just started and keeps the Global Cooldown it started.

7. **Keeps its own 45s cooldown** - Using a `Set Skill Cooldown` action with `Default` enabled. It puts the skill back on its **45s** cooldown, which both finishes had cleared.

8. **Trance visual** - Using `BattleTrance-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates.

> **Watch out:** actions run from top to bottom. Move the `Set Skill Cooldown` action above the second finish, and the skill clears its own cooldown again.

## Play With It

- Remove the `Set Skill Cooldown` action. Battle Trance now finishes its own cooldown too and is ready again right away.

## Key Takeaways

- **`Activate Skill` Action** - Activates another skill of the same entity, as if the player had pressed it.
- **`Finish Skill Cooldowns` Effect** - Finishes every cooldown of its targets, optionally including the Global Cooldown.
- **`Set Skill Cooldown` Action** - Sets the cooldown of the skill that runs it.

---

Previous: [Volley](../02.08-Volley/Volley-ReadMe.md) | Next: [Execute](../02.09-Execute/Execute-ReadMe.md)
