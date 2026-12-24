# Blight

Poison the nearest enemy within **5 meters** for **45 damage every second** over **6 seconds**. Every new Blight from you on the same enemy adds a stack, up to 3.

- **1s Cast Time**
- **15s Cooldown**
- **Global Cooldown**
- **Stacks up to 3**

## What You'll Learn

- Deal damage over time with a ticking **Aura Config**.
- Use **Stacking** to make a repeated aura stronger.

## Main Assets

- `Blight-Skill` - A `Skill Config` asset that applies the poison **aura** to the closest enemy.
- `Blight-Aura` - An `Aura Config` asset with the poison's duration, tick rate and damage.
- `Blight-VFX-Activated` - A prefab with the skill visual effect, spawned when the skill activates.
- `Blight-VFX-Aura` - A prefab with the poison visual effect, shown on the victim while the aura lasts.

## How It's Done

### I. Skill

1. **1s Cast Time** - `Activation Time` must be set to **1s** and `Duration` to **0s**. The skill activates 1 second after you trigger it, and with a `Duration` of **0s** it deactivates right after activating.

2. **15s Cooldown** - `Cooldown` must be set to **15s**. The skill is ready again 15 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Applied to the closest enemy** - Using an `Apply Effect` action on the `Activate` event with an `Add Aura` effect pointed at `Blight-Aura` and a `Closest Enemy` target of `Radius` **5m**.

5. **Credited to the caster** - Using `Instigator Policy` set to `Source Entity` on the `Add Aura` effect. The aura records the player who cast Blight as its **Instigator**, so every tick counts as the caster's damage, however late it lands.

6. **Skill visual** - Using `Blight-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates.

### II. Aura

1. **Damage over time** - Using `Duration` **6s**, `Enable Ticking` switched on with `Tick Interval` **1s**, and a `Damage` effect of **45** in the `On Tick Effects` of `Blight-Aura`. The first tick happens the moment the aura is applied, then one follows every second: seven ticks over the 6 seconds.

2. **Stacks up to 3** - Using `Max Stacks` **3**, `Stack Policy` set to `Instigator` and `Duration Policy` set to `Refresh`. Another Blight from the same caster adds a stack and resets the timer to 6 seconds. The `Damage` effect multiplies by the stack count, so three stacks tick for **135** damage.

3. **Poison visual** - Using `Blight-VFX-Aura` in `View Objects`. It stays on the victim while the aura lasts.

## Play With It

- Set `Cooldown` on `Blight-Skill` to **2s** and cast it three times in a row. The stack count on the victim's aura icon climbs to 3.
- Set `Max Stacks` on `Blight-Aura` to **1**. Each new cast now only resets the timer.
- Set `Initial Tick Offset` on `Blight-Aura` to **1**. The first tick now happens one full `Tick Interval` after the aura is applied, **1s** later, so the poison ticks six times instead of seven.

## Key Takeaways

- **Aura Config** - Defines an aura: a buff or debuff that an entity carries, such as a poison or a shield. The aura has its own duration, ticks and effects, and keeps running after the skill that applied it has deactivated.
- **Stacking** - Applying the same aura to an entity that already carries it adds a stack, up to `Max Stacks`. One poison with three stacks hits three times as hard.
- **Instigator** - Whoever the aura credits for its effects, usually the player who applied it. The poison's damage counts as theirs.

---

Previous: [Rally](../03.02-Rally/Rally-ReadMe.md) | Next: [Cleanse](../03.04-Cleanse/Cleanse-ReadMe.md)
