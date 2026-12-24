# Healing Font

Anyone standing in this pool of light heals **150 health** every second and has an aura while inside.

- **Heals Every 1s**
- **2m Radius**
- **Visual Aura**

## What You'll Learn

- Run effects on everyone inside an area with a **Skill Zone Config**.
- Mark who is inside with a visual-only **aura**.

## Main Assets

- `HealingFont-Zone` - A `Skill Zone Config` asset with the heal and the visual **aura**.
- `HealingFont-Aura` - An `Aura Config` asset with no effects, used only to show the font's icon in the aura list.
- `HealingFont` - A prefab of the font entity, carrying the `Skill Zone` component.
- `HealingFont-VFX-Pool` - A prefab with the pool visual effect, part of the font entity.
- `HealingFont-VFX-Heal` - A prefab with the pulse visual effect, spawned at the font each time it heals someone.

## How It's Done

### I. Zone (Healing Font Entity + Zone Config)

1. **Runs the zone** - Using the `Skill Zone` component with `Config` set to `HealingFont-Zone`.

2. **2m Radius** - Using a sphere collider of **2m** with `Is Trigger` enabled on the prefab's `Quantum Entity Prototype`. A trigger collider doesn't block movement, and the `Skill Zone` component checks every frame which entities overlap it.

3. **Heals Every 1s** - Using `Enable Ticking` switched on with `Tick Interval` **1s**, and a `Heal` effect of **150** in the `On Tick Effects` of `HealingFont-Zone`. The zone ticks on its own clock and heals everyone inside on each tick.

4. **Aura added on enter** - Using an `Add Aura` effect pointed at `HealingFont-Aura` in the `On Enter Effects` of `HealingFont-Zone`, with `Instigator Policy` set to `Source`. The aura records this font as its **Instigator**.

5. **Aura removed on exit** - Using a `Remove Aura` effect pointed at `HealingFont-Aura` in the `On Exit Effects` of `HealingFont-Zone`, with `Instigator Policy` set to `Source`, the same as the `Add Aura` effect. It removes only the aura this font added.

6. **Pool and pulse visuals** - Using `HealingFont-VFX-Pool` inside the prefab, and a `VFX Spawn On Heal` on the prefab that spawns `HealingFont-VFX-Heal` at the font each time it heals someone.

> **Watch out:** every aura added in `On Enter Effects` needs a `Remove Aura` effect in `On Exit Effects`, or the aura follows the player for the rest of the match.

### II. Aura

1. **Visual Aura** - `HealingFont-Aura` has no effects of its own. It only shows the font's icon in the player's aura list, so players can see they stand in the font. The healing comes from the zone.

2. **Lasts while inside** - `Duration` must be set to **-1** (infinite), so the aura stays until the zone removes it.

## Play With It

- Set `Tick Interval` on `HealingFont-Zone` to **0.25s**. The font now heals four times as often.
- Replace the `Heal` effect with a `Damage` effect. The font now burns whoever stands in it.
- Set `Query Interval` on the `Skill Zone` component to **0.5s**. The font now checks who is inside twice per second, so a player who steps in waits up to **0.5s** to get the aura.

## Key Takeaways

- **`Skill Zone Config`** - Defines an area's effects: on enter, on exit, and on every tick for everyone inside.
- **`Skill Zone`** - The component that turns an entity's trigger collider into a zone.
- **`Instigator Policy` on `Remove Aura`** - Resolves the instigator the same way as on `Add Aura`, so the effect removes only the auras with that instigator. `None` removes them no matter who added them.

---

Previous: [Firestorm](../../04-Projectiles/04.05-Firestorm/Firestorm-ReadMe.md) | Next: [Toxic Cloud](../05.02-ToxicCloud/ToxicCloud-ReadMe.md)
