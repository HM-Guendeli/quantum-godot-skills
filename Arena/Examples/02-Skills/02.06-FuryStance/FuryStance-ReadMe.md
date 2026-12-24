# Fury Stance

An aggressive stance you hold until you switch: **15%** more damage dealt and **10%** more damage taken. While it lasts, you carry the **Enraged** mark, which other skills can check.

- **Stance**
- **1s Cooldown**
- **Ignores Global Cooldown**
- **Marks You as Enraged**

## What You'll Learn

- Mark a player with a component using the **Add Component** and **Remove Component** actions.
- Share one slot with other stances using a **Group**.

## Main Assets

- `FuryStance-Skill` - A `Skill Config` asset with the stance's group, combat modifiers and the Enraged mark.
- `Enraged.qtn` - A component with no fields, used as a mark.
- `FuryStance-VFX-Activated` - A prefab with the stance visual effect, spawned when the skill activates.

## How It's Done

1. **Stance** - `Activation Time` must be set to **0s** and `Duration` to **-1** (infinite). The skill activates on the frame you trigger it and stays active until something deactivates it.

2. **1s Cooldown** - `Cooldown` must be set to **1s**. It prevents a player from flickering between stances.

3. **Ignores Global Cooldown** - `Use Global Cooldown` must be disabled, so switching stance leaves your attacks ready.

4. **One stance at a time** - Using `Enable Groups` switched on, `Group` set to `Stance` and `Group Takeover` enabled. Only one stance is active at a time, and activating this one deactivates the stance that was active.

5. **More damage dealt and taken** - Using an `Apply Effect` action on the `Activate` event with a `Modify Combat` effect of `Damage Bonus` **+0.15** and `Damage Reduction` **-0.1**, and a second one on the `Deactivate` event with the inverse.

6. **Marks You as Enraged** - Using an `Add Component` action on the `Activate` event that adds `Enraged`, and a `Remove Component` action on the `Deactivate` event that removes it. The component carries no data: its presence is the whole message, and any system, condition or view can check for it.

7. **Stance visual** - Using `FuryStance-VFX-Activated` in `View Objects`. The view spawns it each time the stance activates.

## Play With It

- Add a `Has Component` condition with `Component` set to `Enraged` to **any other skill**. You can now trigger that skill only while you are Enraged, which Fury Stance guarantees for as long as it is active.

## Key Takeaways

- **`Add Component` and `Remove Component` Actions** - Add a component when the skill activates and remove it when it deactivates.
- **Marker Component** - A component without fields that publishes a fact about an entity for anything else to read.
- **`Has Component` Condition** - Lets a skill trigger only while its caster has a given component, such as the `Enraged` mark.

---

Previous: [Bulwark Stance](../02.06-BulwarkStance/BulwarkStance-ReadMe.md) | Next: [Flame Lance](../02.07-FlameLance/FlameLance-ReadMe.md)
