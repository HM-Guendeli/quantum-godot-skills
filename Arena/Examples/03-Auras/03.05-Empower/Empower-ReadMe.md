# Empower

For **15 seconds** you can use Execute, a heavy strike that your kit holds only while you are empowered.

- **Instant Cast**
- **45s Cooldown**
- **Global Cooldown**
- **Costs 100 Energy**
- **Lasts 15s**

## What You'll Learn

- Grant a skill for a while with the **Add Skill** and **Remove Skill** effects.
- Change what a player can do with an **Aura Config**.

## Main Assets

- `Empower-Skill` - A `Skill Config` asset with the energy cost and the action that applies the empowering **aura** to the player.
- `Empower-Aura` - An `Aura Config` asset that adds `Execute-Skill` to the player while it lasts.
- `Empower-VFX-Aura` - A prefab with the empower visual effect, shown on the player while the aura lasts.

## How It's Done

### I. Skill

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **45s Cooldown** - `Cooldown` must be set to **45s**. The skill is ready again 45 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Costs 100 Energy** - Using a `Has Energy` condition of **100**, required only on trigger, and an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-100**.

5. **Applied to yourself** - Using an `Apply Effect` action on the `Activate` event with an `Add Aura` effect pointed at `Empower-Aura` and a `Self Entity` target.

6. **Fire and forget** - The skill hands the 15 seconds to `Empower-Aura` and deactivates right after activating. Once the Global Cooldown is over, every other skill is ready to use, whatever group it belongs to.

7. **Credited to the caster** - Using `Instigator Policy` set to `Source Entity` on the `Add Aura` effect. The aura records the player who cast Empower as its **Instigator**.

### II. Aura

1. **Lasts 15s** - `Duration` must be set to **15s**. The aura deactivates on its own 15 seconds after it is applied.

2. **Grants Execute** - Using an `Add Skill` effect pointed at `Execute-Skill` in the `On Activate Effects` of `Empower-Aura`. The player can use Execute on the same frame the aura is applied.

3. **Takes Execute back** - Using a `Remove Skill` effect pointed at `Execute-Skill` in the `On Deactivate Effects` of `Empower-Aura`. Execute leaves the player's skills when the aura deactivates.

4. **Empower visual** - Using `Empower-VFX-Aura` in `View Objects`. It stays on the player while the aura lasts.

> **Watch out:** the aura must take back what it granted. Every `Add Skill` effect in the aura's `On Activate Effects` needs a `Remove Skill` effect in its `On Deactivate Effects`.

## Play With It

- Set `Duration` on `Empower-Aura` to **60s**. Execute now stays available for a whole minute.

## Key Takeaways

- **`Add Skill` and `Remove Skill` Effects** - Add a skill to an entity and remove it again while the game runs.
- **Runtime Skills** - An entity's skills can change at any time. Its `Skills` component always holds what it can do right now.
- **Why an Aura** - A skill that stayed active for 15 seconds would hold its group for that long and block the other skills in it. The aura carries the timer instead, so the Empower skill deactivates right away and leaves its group to the other skills. The aura also owns Execute: removing it early, for example with a `Remove Aura` effect, takes Execute away with it. If the Empower skill granted Execute itself, the skill would have to be removed to take Execute back.

---

Previous: [Cleanse](../03.04-Cleanse/Cleanse-ReadMe.md) | Next: [Contagion](../03.06-Contagion/Contagion-ReadMe.md)
