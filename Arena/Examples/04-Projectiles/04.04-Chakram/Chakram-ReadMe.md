# Chakram

A spinning blade that flies out and returns to you, dealing **110 damage** to every enemy it passes on the way out and again on the way back. It breaks on the first wall.

- **Instant Cast**
- **10s Cooldown**
- **Global Cooldown**
- **Costs 150 Energy**
- **Returns to You**

## What You'll Learn

- Bring a projectile back to its caster with the **Boomerang** component.
- Hit the same enemy again on the way back.

## Main Assets

- `Chakram-Skill` - A `Skill Config` asset with the energy cost and the action that spawns the blade **projectile**.
- `Chakram` - A prefab of the blade entity, carrying the `Boomerang` component.
- `Chakram-Projectile` - A `Skill Projectile Config` asset with the damage of each hit.
- `Chakram-VFX-Flight` - A prefab with the spinning blade visual effect, part of the blade entity.

## How It's Done

### I. Skill

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **10s Cooldown** - `Cooldown` must be set to **10s**. The skill is ready again 10 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Costs 150 Energy** - Using a `Has Energy` condition of **150**, required only on trigger, and an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-150**.

5. **Spawns the blade** - Using a `Spawn Entity` action with `ChakramEntityPrototype` as its `Prototype`. `Auto Destroy` disabled makes the blade live separately from the skill's activation cycle, so it keeps flying after the skill deactivates.

6. **From your hand, along your aim** - Using a `Transform` target as `Locations`, with `Position` **(0, 1.1m, 0.5m)** in `Local` space. The blade appears at chest height, half a meter in front of the caster, facing the same way.

### II. Projectile (Chakram Entity + Projectile Config)

1. **Returns to You** - Using the `Boomerang` component with `Speed` **12m/s**, `Return Time` **0.6s** and `Catch Radius` **0.6m**. The blade flies straight ahead for 0.6 seconds, about 7 meters, then turns and flies back to its owner, the caster. It disappears once it is within 0.6 meters of them.

2. **Detects what it touches** - Using the `Skill Projectile` component with `Radius` **0.5m**, `Layer Mask` set to **Everything** and `Query Options` set to **Hit Statics**, **Hit Kinematics** and **Hit Dynamics**. Every frame the component sweeps a sphere of that radius along the whole path the projectile moved, so even a fast projectile can't skip past a target.

3. **Hits on the way out and back** - Using the `Skill Projectile` component with `Config` set to `Chakram-Projectile`, `Hit Dynamics` enabled and `Hit Once` disabled. The blade touches an enemy on the way out and touches them again on the way back, and each touch counts as a hit.

4. **Breaks on walls** - Using `Hit Statics` and `Destroy On Static Hit` enabled. The first wall destroys the blade, on either leg of the flight.

5. **110 damage per hit** - Using a `Damage` effect of **110** in the `On Hit Effects` of `Chakram-Projectile`. With no `Target` set, each hit damages the enemy the blade touched, so an enemy caught on both legs takes 220.

6. **Blade visual** - Using `Chakram-VFX-Flight` inside the prefab.

> **Watch out:** a hit happens when the blade starts touching an enemy. An enemy who is still inside the blade while it turns around is touched only once.

## Play With It

- Enable `Hit Once` on the `Skill Projectile` component. The blade now hits each enemy only on the way out.
- Set `Return Time` on the `Boomerang` component to **1.2s**. The blade now flies about 14 meters before it turns.

## Key Takeaways

- **`Boomerang`** - A sample component that flies a projectile forward for `Return Time`, then back to its owner, so every enemy on its path can be passed twice.
- **`Hit Once`** - A projectile hits an entity when it starts touching it. With `Hit Once` disabled, a later touch of the same entity, such as the blade's return pass, counts as a new hit.
- **`Affect Once`** - Each entity receives the hit effects at most once during the whole flight. It is disabled too, because otherwise the return hits would still happen but deal no further damage.

---

Previous: [Venom Dart](../04.03-VenomDart/VenomDart-ReadMe.md) | Next: [Firestorm](../04.05-Firestorm/Firestorm-ReadMe.md)
