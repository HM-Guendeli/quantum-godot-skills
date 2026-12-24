# Iron Skin

Harden your skin and take **30%** less damage for **8 seconds**.

- **Instant Cast**
- **40s Cooldown**
- **Global Cooldown**
- **Lasts 8s**

## What You'll Learn

- Apply an aura to yourself with the **Add Aura** effect.
- Change a stat for as long as an aura lasts with the **On Activate Effects** and **On Deactivate Effects** of an **Aura Config**.

## Main Assets

- `IronSkin-Skill` - A `Skill Config` asset that applies the protection **aura** to the player.
- `IronSkin-Aura` - An `Aura Config` asset with the protection's duration and damage reduction.
- `IronSkin-VFX-Aura` - A prefab with the iron skin visual effect, shown on the player while the aura lasts.

## How It's Done

### I. Skill

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **40s Cooldown** - `Cooldown` must be set to **40s**. The skill is ready again 40 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Applied to yourself** - Using an `Apply Effect` action on the `Activate` event with an `Add Aura` effect pointed at `IronSkin-Aura` and a `Self Entity` target.

5. **Credited to the caster** - Using `Instigator Policy` set to `Source Entity` on the `Add Aura` effect. The aura records the player who cast Iron Skin as its **Instigator**.

### II. Aura

1. **Lasts 8s** - `Duration` must be set to **8s**. The aura deactivates on its own 8 seconds after it is applied.

2. **30% less damage taken** - Using a `Modify Combat` effect with `Damage Reduction` **+0.3** in the `On Activate Effects` of `IronSkin-Aura`, and the exact inverse in its `On Deactivate Effects`. The protection switches on when the aura activates and off when it deactivates.

3. **Iron skin visual** - Using `IronSkin-VFX-Aura` in `View Objects`. It stays on the player while the aura lasts.

> **Watch out:** the aura itself must undo what it did. Every change in the aura's `On Activate Effects` needs its opposite in its `On Deactivate Effects`.

## Play With It

- Set `Duration` on `IronSkin-Aura` to **20s**. The protection now lasts 20 seconds.
- Set `Damage Reduction` on the `Modify Combat` effect to **+0.5** in the `On Activate Effects` of `IronSkin-Aura` and **-0.5** in its `On Deactivate Effects`. Iron Skin now halves the damage you take.

## Key Takeaways

- **`Add Aura` Effect** - A Skill Effect that applies an aura to its targets.
- **Aura `On Activate Effects` and `On Deactivate Effects`** - The effects of an Aura Config that run when the aura activates and when it deactivates, such as a stat change and its reversal.
- **When to Use a Skill** - For something an entity does. A skill lives on its owner and deactivates when the owner loses it or dies. It runs one cast at a time, always through the same `Trigger`, `Activate`, `Tick` and `Deactivate` events, and only when its conditions, cooldown, charges, the Global Cooldown and its group allow it. A skill in a group also blocks the other skills of that group while it casts or runs.
- **When to Use an Aura** - For something that is true about an entity for a while. Skills, zones, projectiles and other auras can apply it to any entity with an `Auras` component. It keeps running on its carrier for its `Duration`, even after the skill that applied it has deactivated, and is removed when the carrier is destroyed. Auras can stack and refresh their timer, run Skill Effects only, and have no conditions, cooldowns, charges or cast time.

---

Previous: [Siphon](../../02-Skills/02.10-Siphon/Siphon-ReadMe.md) | Next: [Rally](../03.02-Rally/Rally-ReadMe.md)
