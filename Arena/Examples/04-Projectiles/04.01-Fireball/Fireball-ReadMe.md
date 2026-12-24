# Fireball

Hurl a ball of fire that bursts on the first thing it touches, dealing **250 damage** to every enemy within **2 meters** of the blast.

- **1.5s Cast Time**
- **5s Cooldown**
- **Global Cooldown**
- **Flies at 12m/s**

## What You'll Learn

- Spawn a projectile with the **Spawn Entity** action and the **Skill Projectile** component.
- Deal damage around the impact with **On Hit Effects** and a Skill Target.

## Main Assets

- `Fireball-Skill` - A `Skill Config` asset that spawns the fireball **projectile**.
- `Fireball` - A prefab of the flying fireball entity.
- `Fireball-Projectile` - A `Skill Projectile Config` asset with the impact damage and the blast area.
- `Fireball-VFX-Flight` - A prefab with the flying fire visual effect, part of the fireball entity.
- `Fireball-VFX-Impact` - A prefab with the explosion visual effect, spawned where the fireball bursts.

## How It's Done

### I. Skill

1. **1.5s Cast Time** - `Activation Time` must be set to **1.5s** and `Duration` to **0s**. The skill activates 1.5 seconds after you trigger it, and with a `Duration` of **0s** it deactivates right after activating.

2. **Stand still to cast** - Using an `Is Stationary` condition with `Max Speed` **0.1**, required on trigger and while activating. Moving refuses the press, and moving during the cast interrupts it.

3. **5s Cooldown** - `Cooldown` must be set to **5s**. The skill is ready again 5 seconds after it activates.

4. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

5. **Spawns the fireball** - Using a `Spawn Entity` action with `FireballEntityPrototype` as its `Prototype`. `Auto Destroy` disabled makes the fireball live separately from the skill's activation cycle, so it keeps flying after the skill deactivates.

6. **From your hand, along your aim** - Using a `Transform` target as `Locations`, with `Position` **(0, 1.1m, 0.5m)** in `Local` space. The fireball appears at chest height, half a meter in front of the caster, facing the same way.

> **Watch out:** `Auto Destroy` on the `Spawn Entity` action destroys the spawned entity when the skill deactivates. This skill deactivates right after activating, so `Auto Destroy` must stay disabled or the fireball vanishes on the frame it appears.

### II. Projectile (Fireball Entity + Projectile Config)

1. **Flies at 12m/s** - Using the `Move Forward` component with `Speed` **12m/s**. The fireball flies straight ahead.

2. **Detects what it touches** - Using the `Skill Projectile` component with `Radius` **0.5m**, `Layer Mask` set to **Everything** and `Query Options` set to **Hit Statics**, **Hit Kinematics** and **Hit Dynamics**. Every frame the component sweeps a sphere of that radius along the whole path the projectile moved, so even a fast projectile can't skip past a target.

3. **Bursts on the first hit** - Using the `Skill Projectile` component with `Config` set to `Fireball-Projectile`, `Hit Statics` and `Hit Dynamics` enabled, so walls and players both count as hits, and `Destroy On Static Hit` and `Destroy On Dynamic Hit` enabled, so the first hit destroys the fireball.

4. **Damage around the impact** - Using a `Damage` effect of **250** in the `On Hit Effects` of `Fireball-Projectile`, and an `Enemies In Circle` target of `Radius` **2m** as its `Target`. The damage goes to a fresh search around the impact point: every enemy within 2 meters.

5. **Flight and impact visuals** - Using `Fireball-VFX-Flight` inside the prefab, and a `VFX Projectile Impact` that spawns `Fireball-VFX-Impact` where the fireball bursts.

## Play With It

- Set `Speed` on the `Move Forward` component to **4m/s**. The fireball now drifts slowly enough to dodge.
- Set `Radius` on the `Enemies In Circle` target to **5m**. One fireball now hits a whole group.

## Key Takeaways

- **`Spawn Entity` Action** - Creates an entity from a prototype when the skill activates. The entity is owned by the player whose skill spawned it, and records that skill as its source.
- **`Skill Projectile`** - A component that turns an entity's contacts into hits and runs the effects of its **Skill Projectile Config**.
- **`On Hit Effects` and `Target`** - With a Target, the hit effects go to whoever that Target finds around the impact.

---

Previous: [Burst](../../03-Auras/03.07-Burst/Burst-ReadMe.md) | Next: [Piercing Bolt](../04.02-PiercingBolt/PiercingBolt-ReadMe.md)
