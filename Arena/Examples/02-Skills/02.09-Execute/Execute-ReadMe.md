# Execute

A heavy strike: **575 damage** to the nearest enemy within **3 meters**.

- **Instant Cast**
- **7s Cooldown**
- **Global Cooldown**
- **Costs 120 Energy**
- **Granted at Runtime**

## What You'll Learn

- Give a skill an energy cost with the **Has Energy** condition and the **Modify Energy** effect.
- Strike a single enemy with the **Closest Enemy** target.

## Main Assets

- `Execute-Skill` - A `Skill Config` asset with the energy cost and the strike.
- `Execute-VFX-Activated` - A prefab with the strike visual effect, spawned when the skill activates.

## How It's Done

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **7s Cooldown** - `Cooldown` must be set to **7s**. The skill is ready again 7 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Costs 120 Energy** - Using a `Has Energy` condition of **120**, required only on trigger, and an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-120**.

5. **Damage to the nearest enemy** - Using a second `Apply Effect` action on the `Activate` event with a `Damage` effect of **575** and a `Closest Enemy` target of `Radius` **3m**.

6. **Granted at Runtime** - Using the `Add Skill` effect of `Empower-Aura`, which the Empower skill applies. The aura adds Execute to the player when it activates and removes it again when it deactivates, 15 seconds later. Everything about the skill still lives in its own Skill Config.

7. **Strike visual** - Using `Execute-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates. A `VFX Camera Shake` component shakes the camera at the moment of impact.

## Play With It

- Add `Execute-Skill` to one of the categories of the `UI Skill Picker` in `UISkillPicker.prefab`. It can now be equipped at the Skills Management ring like any other skill.

## Key Takeaways

- **`Has Energy` Condition and `Modify Energy` Effect** - The pair that checks the energy cost and then spends it.
- **`Closest Enemy` Target** - Returns the single nearest living enemy within its radius.
- **Runtime Skills** - A skill added while the game runs is an ordinary skill with its own Skill Config.

---

Previous: [Battle Trance](../02.09-BattleTrance/BattleTrance-ReadMe.md) | Next: [Siphon](../02.10-Siphon/Siphon-ReadMe.md)
