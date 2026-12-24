# Mend

Heal yourself for **675 health** at a cost of **300 energy**.

- **1s Cast Time**
- **15s Cooldown**
- **Global Cooldown**

## What You'll Learn

- Allow or refuse skill activation with a **Skill Condition**.
- Run several **Skill Actions** in order.

## Main Assets

- `Mend-Skill` - A `Skill Config` asset with the energy check, the energy cost and the heal effect.
- `Mend-VFX-Activated` - A prefab with the healing visual effect, spawned when the skill activates.

## How It's Done

1. **1s Cast Time** - `Activation Time` must be set to **1s** and `Duration` to **0s**. The skill activates 1 second after you trigger it, and with a `Duration` of **0s** it deactivates right after activating.

2. **15s Cooldown** - `Cooldown` must be set to **15s**. The skill is ready again 15 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Energy check** - Using a `Has Energy` condition with `Amount` **300** in `Conditions`, required only on trigger. The skill triggers only when the caster has at least 300 energy.

5. **Energy cost** - Using an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-300** and a `Self Entity` target. The energy is spent when the cast completes.

6. **Heal** - Using a second `Apply Effect` action on the `Activate` event with a `Heal` effect of **675** and a `Self Entity` target. Actions run from top to bottom, so the energy is spent first.

7. **Healing visual** - Using `Mend-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates.

> **Watch out:** the condition only checks the energy. The `Modify Energy` effect is what spends it, so a skill with an energy cost needs both.

## Play With It

- Set `Amount` on the `Has Energy` condition to **500** and on the `Modify Energy` effect to **-500**. Each Mend now takes half of your energy bar.
- Replace the heal's `Self Entity` target with an `Enemies In Cone` target. Mend now heals the enemies in front of you.

## Key Takeaways

- **Skill Condition** - Decides whether a skill may trigger, activate or keep running.
- **Skill Condition Phases** - Each condition defines when it is checked and must be valid: on trigger, on activate, while activating or while active.
- **Skill Action Ordering** - A skill's actions run from top to bottom within each event.

---

Previous: [Slash](../01.01-Slash/Slash-ReadMe.md) | Next: [Guard](../01.03-Guard/Guard-ReadMe.md)
