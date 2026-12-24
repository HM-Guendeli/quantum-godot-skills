# Cinder Trail

Drop a **3 meter** burn zone under you. Anyone inside except you takes **35 damage** every **0.5 seconds** until they leave or the zone burns out.

- **Instant Cast**
- **12s Cooldown**
- **Global Cooldown**
- **Lasts 6s**

## What You'll Learn

- Damage everyone inside a zone on its own clock with the **On Tick Effects** of a **Skill Zone Config**.
- Spare the caster with **Ignore Owner**.

## Main Assets

- `CinderTrail-Skill` - A `Skill Config` asset that places the burn **zone** under the player.
- `CinderTrail` - A prefab of the burn zone entity, carrying the `Skill Zone` component.
- `CinderTrail-Zone` - A `Skill Zone Config` asset with the burn zone.
- `CinderTrail-VFX` - A prefab with the fire visual effect, part of the burn zone entity.

## How It's Done

### I. Skill

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **12s Cooldown** - `Cooldown` must be set to **12s**. The skill is ready again 12 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Places the burn zone** - Using a `Spawn Entity` action with `CinderTrailEntityPrototype` as its `Prototype` and a `Ground Raycast` target as `Locations`. The ground under the caster is found with a raycast, so the zone lies flat on the floor. `Auto Destroy` disabled makes the zone live separately from the skill's activation cycle, so it stays after the skill deactivates.

### II. Zone (Cinder Trail Entity + Zone Config)

1. **Runs the zone** - Using the `Skill Zone` component with `Config` set to `CinderTrail-Zone`.

2. **3m Radius** - Using a sphere collider of **3m** with `Is Trigger` enabled on the prefab's `Quantum Entity Prototype`. A trigger collider doesn't block movement, and the `Skill Zone` component checks every frame which entities overlap it.

3. **Lasts 6s** - Using the `Auto Despawn` component with `Time` **6s** on the prefab.

4. **35 damage every 0.5s** - Using `Enable Ticking` switched on with `Tick Interval` **0.5s**, and a `Damage` effect of **35** in the `On Tick Effects` of `CinderTrail-Zone`. Everyone inside takes damage on each tick, and leaving the zone takes a player off its list.

5. **Spares the caster** - Using `Ignore Owner` enabled on the `Damage` effect. The zone is owned by the player whose skill spawned it, so the burn skips the player who dropped it.

6. **Fire visual** - Using `CinderTrail-VFX` inside the prefab.

## Play With It

- Set `Tick Interval` on `CinderTrail-Zone` to **0.1s** and `Amount` on its `Damage` effect to **7**. The damage per second stays the same, and the burn feels smoother.
- Disable `Ignore Owner` on the `Damage` effect. The zone now burns you too.
- Set `Query Interval` on the `Skill Zone` component to **0.5s**. Each burn zone now checks who is inside twice per second, which costs less with many zones on the ground.

## Key Takeaways

- **Zone `On Tick Effects`** - The effects of a Skill Zone Config that run on the zone's own clock for everyone inside.
- **`Ignore Owner`** - A `Damage` effect setting that skips whoever the damage source belongs to.
- **`Ground Raycast` Target** - Returns the point on the ground under the caster, found with a raycast.

---

Previous: [Toxic Cloud](../05.02-ToxicCloud/ToxicCloud-ReadMe.md) | Next: [Lava Vent](../05.04-LavaVent/LavaVent-ReadMe.md)
