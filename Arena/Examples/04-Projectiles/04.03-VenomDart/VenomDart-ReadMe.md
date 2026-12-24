# Venom Dart

A light dart that deals **90 damage** and poisons whoever it hits with Blight: **45 damage every second** for **6 seconds**.

- **Instant Cast**
- **8s Cooldown**
- **Global Cooldown**
- **Flies at 14m/s**

## What You'll Learn

- Deliver an aura with a projectile's **On Hit Effects**.
- Give a delivered aura its own timing with **Aura Overrides**.

## Main Assets

- `VenomDart-Skill` - A `Skill Config` asset that spawns the dart **projectile**.
- `VenomDart` - A prefab of the flying dart entity.
- `VenomDart-Projectile` - A `Skill Projectile Config` asset with the hit damage and the Blight **aura** it applies.
- `VenomDart-VFX-Flight` - A prefab with the dart visual effect, part of the dart entity.
- `VenomDart-VFX-Impact` - A prefab with the impact visual effect, spawned where the dart hits.

## How It's Done

### I. Skill

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **8s Cooldown** - `Cooldown` must be set to **8s**. The skill is ready again 8 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Spawns the dart** - Using a `Spawn Entity` action with `VenomDartEntityPrototype` as its `Prototype`. `Auto Destroy` disabled makes the dart live separately from the skill's activation cycle, so it keeps flying after the skill deactivates.

5. **From your hand, along your aim** - Using a `Transform` target as `Locations`, with `Position` **(0, 1.1m, 0.5m)** in `Local` space. The dart appears at chest height, half a meter in front of the caster, facing the same way.

### II. Projectile (Venom Dart Entity + Projectile Config)

1. **Flies at 14m/s** - Using the `Move Forward` component with `Speed` **14m/s**.

2. **Detects what it touches** - Using the `Skill Projectile` component with `Radius` **0.25m**, `Layer Mask` set to **Everything** and `Query Options` set to **Hit Statics**, **Hit Kinematics** and **Hit Dynamics**. Every frame the component sweeps a sphere of that radius along the whole path the projectile moved, so even a fast projectile can't skip past a target.

3. **Stops at the first hit** - Using the `Skill Projectile` component with `Config` set to `VenomDart-Projectile`, and `Hit Statics`, `Hit Dynamics`, `Destroy On Static Hit` and `Destroy On Dynamic Hit` enabled. Walls and players both end the flight.

4. **Hit damage** - Using a `Damage` effect of **90** in the `On Hit Effects` of `VenomDart-Projectile`. With no `Target` set, the effects go to the player the dart hit.

5. **Poisons the target** - Using an `Add Aura` effect pointed at `Blight-Aura`, next in the same `On Hit Effects`.

6. **Credited to the caster** - Using `Instigator Policy` set to `Instigator Entity` on the `Add Aura` effect. The source of the hit is the dart. `Instigator Entity` looks through it to the player who fired it, so the poison is theirs and stacks with their other Blights.

7. **First tick one second later** - Using the `Aura Overrides` of the `Add Aura` effect, with the `Initial Tick Offset` override switched on and set to **1**. The Blight is created with its first tick one full second after the dart's damage, and `Blight-Aura` itself stays unchanged.

8. **Dart and impact visuals** - Using `VenomDart-VFX-Flight` inside the prefab, and a `VFX Projectile Impact` that spawns `VenomDart-VFX-Impact` where the dart hits.

## Play With It

- Switch off the `Initial Tick Offset` override in the `Aura Overrides` of the `Add Aura` effect. The first Blight tick now follows right after the dart's damage.
- Set `Amount` on the `Damage` effect to **0**. The dart now only poisons.

## Key Takeaways

- **Aura on Hit** - An `Add Aura` effect in `On Hit Effects` turns a projectile into a delivery for any aura.
- **`Aura Overrides`** - Let an `Add Aura` effect change the aura's `Duration`, `Tick Interval`, `Initial Tick Offset` or `Stacks` for this delivery only. The values are applied before the aura is created, so the Aura Config stays as it is.
- **`Instigator Entity`** - An `Instigator Policy` that records the player behind the source, so the dart's poison is credited to the player who fired it.

---

Previous: [Piercing Bolt](../04.02-PiercingBolt/PiercingBolt-ReadMe.md) | Next: [Chakram](../04.04-Chakram/Chakram-ReadMe.md)
