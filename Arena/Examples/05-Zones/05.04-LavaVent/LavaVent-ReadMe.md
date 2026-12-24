# Lava Vent

Anyone standing in this vent of lava burns for **150 damage** every second and has an aura while inside.

- **Burns Every 1s**
- **1.5m Radius**
- **Visual Aura**

## What You'll Learn

- Build a hazard area with a **Skill Zone Config**.
- Mark who is inside with a visual-only **aura**.

## Main Assets

- `LavaVent-Zone` - A `Skill Zone Config` asset with the burn and the visual **aura**.
- `LavaVent-Aura` - An `Aura Config` asset with no effects, used only to show the vent's icon in the aura list.
- `LavaVent` - A prefab of the vent entity, carrying the `Skill Zone` component.
- `LavaVent-VFX` - A prefab with the lava visual effect, part of the vent entity.

## How It's Done

### I. Zone (Lava Vent Entity + Zone Config)

1. **Runs the zone** - Using the `Skill Zone` component with `Config` set to `LavaVent-Zone`. The vent has no owner, so it is the source of its own damage.

2. **1.5m Radius** - Using a sphere collider of **1.5m** with `Is Trigger` enabled on the prefab's `Quantum Entity Prototype`. A trigger collider doesn't block movement, and the `Skill Zone` component checks every frame which entities overlap it.

3. **Burns Every 1s** - Using `Enable Ticking` switched on with `Tick Interval` **1s**, and a `Damage` effect of **150** in the `On Tick Effects` of `LavaVent-Zone`. The vent burns everyone inside on each tick.

4. **Aura added on enter** - Using an `Add Aura` effect pointed at `LavaVent-Aura` in the `On Enter Effects` of `LavaVent-Zone`, with `Instigator Policy` set to `Source`. The aura records this vent as its **Instigator**.

5. **Aura removed on exit** - Using a `Remove Aura` effect pointed at `LavaVent-Aura` in the `On Exit Effects` of `LavaVent-Zone`, with `Instigator Policy` set to `Source`, the same as the `Add Aura` effect. It removes only the aura this vent added.

6. **Lava visual** - Using `LavaVent-VFX` inside the prefab.

### II. Aura

1. **Visual Aura** - `LavaVent-Aura` has no effects of its own. It only shows the vent's icon in the player's aura list, so players can see they stand in lava. The damage comes from the zone.

2. **Lasts while inside** - `Duration` must be set to **-1** (infinite), so the aura stays until the zone removes it.

## Play With It

- Set `Amount` on the `Damage` effect of `LavaVent-Zone` to **300**. The vents now burn twice as hard.
- Set `Query Interval` on the `Skill Zone` component to **0.25s**. Each vent now checks who is inside four times per second, which costs less with many vents in the map.

## Key Takeaways

- **Ownerless Zone** - A zone with no owner is its own source, so its damage comes from the vent itself, not from a player.
- **Visual Aura** - An aura with no effects that only shows an icon while a player stands inside a zone.

---

Previous: [Cinder Trail](../05.03-CinderTrail/CinderTrail-ReadMe.md)
