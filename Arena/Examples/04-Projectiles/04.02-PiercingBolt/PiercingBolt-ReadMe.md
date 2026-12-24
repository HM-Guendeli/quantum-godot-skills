# Piercing Bolt

A fast bolt that passes through enemies, dealing **180 damage** to each one it touches, and stops at the first wall.

- **1s Cast Time**
- **10s Cooldown**
- **Global Cooldown**
- **Flies at 18m/s**

## What You'll Learn

- Damage whatever a projectile touches with **On Hit Effects**.
- Let a projectile pass through enemies and hit each of them once.

## Main Assets

- `PiercingBolt-Skill` - A `Skill Config` asset that spawns the bolt **projectile**.
- `PiercingBolt` - A prefab of the flying bolt entity.
- `PiercingBolt-Projectile` - A `Skill Projectile Config` asset with the damage dealt on each hit.
- `PiercingBolt-VFX-Flight` - A prefab with the bolt visual effect, part of the bolt entity.

## How It's Done

### I. Skill

1. **1s Cast Time** - `Activation Time` must be set to **1s** and `Duration` to **0s**. The skill activates 1 second after you trigger it, and with a `Duration` of **0s** it deactivates right after activating.

2. **10s Cooldown** - `Cooldown` must be set to **10s**. The skill is ready again 10 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Spawns the bolt** - Using a `Spawn Entity` action with `PiercingBoltEntityPrototype` as its `Prototype`. `Auto Destroy` disabled makes the bolt live separately from the skill's activation cycle, so it keeps flying after the skill deactivates.

5. **From your hand, along your aim** - Using a `Transform` target as `Locations`, with `Position` **(0, 1.1m, 0.5m)** in `Local` space. The bolt appears at chest height, half a meter in front of the caster, facing the same way.

### II. Projectile (Piercing Bolt Entity + Projectile Config)

1. **Flies at 18m/s** - Using the `Move Forward` component with `Speed` **18m/s**.

2. **Detects what it touches** - Using the `Skill Projectile` component with `Radius` **0.25m**, `Layer Mask` set to **Everything** and `Query Options` set to **Hit Statics**, **Hit Kinematics** and **Hit Dynamics**. Every frame the component sweeps a sphere of that radius along the whole path the projectile moved, so even a fast projectile can't skip past a target.

3. **Passes through enemies** - Using the `Skill Projectile` component with `Config` set to `PiercingBolt-Projectile`, `Hit Dynamics` enabled and `Destroy On Dynamic Hit` disabled. Hitting an enemy applies the damage, and the bolt keeps flying.

4. **Each enemy once** - Using `Hit Once` and `Affect Once` enabled. An enemy who touches the bolt a second time, for example by stepping back into its path, takes no second hit.

5. **Stops at walls** - Using `Hit Statics` and `Destroy On Static Hit` enabled. The first wall ends the flight.

6. **Damage to each enemy hit** - Using a `Damage` effect of **180** in the `On Hit Effects` of `PiercingBolt-Projectile`. With no `Target` set, the effects go to the enemy the bolt touched.

7. **Bolt visual** - Using `PiercingBolt-VFX-Flight` inside the prefab.

> **Watch out:** a hit happens when the bolt starts touching an entity. Staying inside the bolt does not repeat it, so `Hit Once` on the `Skill Projectile` component only matters when the same entity touches the bolt again.

## Play With It

- Enable `Destroy On Dynamic Hit` on the `Skill Projectile` component. The bolt now stops at the first enemy it hits.
- Set `Target` on `PiercingBolt-Projectile` to an `Enemies In Circle` target of `Radius` **2m**. Every enemy the bolt touches now also damages the enemies around them, and `Affect Once` keeps anyone from taking the damage twice.
- Set `Speed` on the `Move Forward` component to **40m/s**. The bolt now crosses the arena almost instantly.

## Key Takeaways

- **`Destroy On Static Hit` and `Destroy On Dynamic Hit`** - Decide separately whether hitting a wall or an entity ends a projectile's flight.
- **`Hit Once`** - A projectile hits an entity when it starts touching it. `Hit Once` ignores any later touch of the same entity, for example when an enemy steps out of the projectile's path and back in.
- **`Affect Once`** - Each entity receives the hit effects at most once during the whole flight, however many hits reach it.
- **Where They Differ** - A piercing projectile with a 2m blast flies through two enemies standing side by side. Touching the first enemy is one hit, and its blast damages both. Touching the second enemy is a new hit, so `Hit Once` lets it through, and its blast finds both enemies again. `Affect Once` is what keeps them from taking the damage twice. Without a blast, as in this lesson, only the touched enemy is affected, so `Hit Once` alone gives the same result.
- **Hit Effects without a Target** - The effects go to whatever the projectile touched.

---

Previous: [Fireball](../04.01-Fireball/Fireball-ReadMe.md) | Next: [Venom Dart](../04.03-VenomDart/VenomDart-ReadMe.md)
