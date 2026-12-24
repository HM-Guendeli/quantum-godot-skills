# Cleanse

Shake off poison: remove every Blight you carry, and the Contagion that keeps adding more.

- **Instant Cast**
- **3s Cooldown**
- **Global Cooldown**
- **Requires Blight**

## What You'll Learn

- Check for an aura with the **Has Aura** condition.
- Remove auras with the **Remove Aura** effect.

## Main Assets

- `Cleanse-Skill` - A `Skill Config` asset with the poison check and the two **aura** removals.
- `Cleanse-VFX-Activated` - A prefab with the cleansing visual effect, spawned when the skill activates.
- `Cleanse-VFX-Failed` - A prefab with the refusal visual effect, spawned when a press is refused.

## How It's Done

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **3s Cooldown** - `Cooldown` must be set to **3s**. The skill is ready again 3 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Requires Blight** - Using a `Has Aura` condition pointed at `Blight-Aura`, required only on trigger. The skill triggers only while the player carries Blight.

5. **Removes Blight** - Using an `Apply Effect` action on the `Activate` event with a `Remove Aura` effect pointed at `Blight-Aura` and a `Self Entity` target. It removes every Blight the player carries, whoever applied it.

6. **Removes Contagion** - Using a second `Apply Effect` action on the `Activate` event with a `Remove Aura` effect pointed at `Contagion-Aura`. The plague that keeps adding Blight goes with it.

7. **Cleansing and refusal visuals** - Using `Cleanse-VFX-Activated` and `Cleanse-VFX-Failed` in `View Objects`. The `Spawn Event` on the second prefab's `Skill View Object` component is set to `Failed`, so it plays whenever a press is refused.

## Play With It

- Remove the `Has Aura` condition. Cleanse can now be cast at any time.

## Key Takeaways

- **`Has Aura` Condition** - Lets a skill trigger only while its owner carries a given aura.
- **`Remove Aura` Effect** - Removes every copy of an aura from its targets.

---

Previous: [Blight](../03.03-Blight/Blight-ReadMe.md) | Next: [Empower](../03.05-Empower/Empower-ReadMe.md)
