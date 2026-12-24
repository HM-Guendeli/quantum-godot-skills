# Firestorm

Call a meteor down on a spot up to **14 meters** away. It deals **2000 damage** to every enemy within **3 meters** of the spot and bursts into **three embers** that arc away from it evenly, **120°** apart. After **0.5 seconds** each ember explodes, dealing **200 damage** to every enemy within **1 meter**.

- **2s Cast Time**
- **30s Cooldown**
- **Global Cooldown**
- **Costs 400 Energy**
- **14m Range**

## What You'll Learn

- Fly a projectile straight to the aimed spot with the **Move To Target** component.
- Hand data to a spawned entity with **On Spawn Effects**.
- Make a projectile hit at a set time with **Lifetime** and **Hit On Expire**.
- Spawn more projectiles from a projectile's hit with the **Spawn Projectiles** effect.
- Throw projectiles in an arc with the **Ballistic** component.
- Drop a projectile from the sky with the **Aim Location** target.

## Main Assets

- `Firestorm-Skill` - A `Skill Config` asset with the energy cost and the action that drops the meteor **projectile**.
- `Firestorm` - A prefab of the falling meteor entity, carrying the `Move To Target` component.
- `Firestorm-Projectile` - A `Skill Projectile Config` asset with the meteor's damage and the ember split.
- `Ember` - A prefab of the ember entity, carrying the `Ballistic` component.
- `Ember-Projectile` - A `Skill Projectile Config` asset with each ember's blast.
- `SpawnProjectilesEffect` - A custom Skill Effect script that launches new projectiles evenly around the impact.
- `Firestorm-VFX-Flight` - A prefab with the meteor visual effect, part of the meteor entity.
- `Firestorm-VFX-Impact` - A prefab with the meteor's impact visual effect, spawned where it lands.
- `Ember-VFX-Flight` - A prefab with the ember visual effect, part of the ember entity.
- `Ember-VFX-Impact` - A prefab with the ember's blast visual effect, spawned where it explodes.

## How It's Done

### I. Skill

1. **2s Cast Time** - `Activation Time` must be set to **2s** and `Duration` to **0s**. The skill activates 2 seconds after you trigger it, and with a `Duration` of **0s** it deactivates right after activating.

2. **Stand still to cast** - Using an `Is Stationary` condition with `Max Speed` **0.1**, required on trigger and while activating. Moving refuses the press, and moving during the cast interrupts it.

3. **30s Cooldown** - `Cooldown` must be set to **30s**. The skill is ready again 30 seconds after it activates.

4. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

5. **Costs 400 Energy** - Using a `Has Energy` condition of **400**, required only on trigger, and an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-400**.

6. **14m Range** - Using an `Aim Range` condition with `Range` **14m**, required only on trigger. Pressing the key shows a circle of `Aim Radius` **3m** under the mouse, the size of the meteor's blast, and clicking stores the spot in the skill's `Skill Aim` data. A spot too far away is refused.

7. **Drops the meteor** - Using a `Spawn Entity` action with `FirestormEntityPrototype` as its `Prototype`. `Auto Destroy` disabled makes the meteor live separately from the skill's activation cycle, so it keeps falling after the skill deactivates. A `Set Move Target Position` effect in its `On Spawn Effects` hands the aimed spot to the new meteor.

8. **From the sky** - Using an `Aim Location` target with `Offset` **(8m, 24m, 0)** as `Locations`. The offset is measured in the caster's view, so the meteor appears 24 meters up and 8 meters to the right of the chosen spot, pointing at it: a steep 72° dive from the right side of the screen, 25.3 meters long.

### II. Projectile (Meteor Entity + Projectile Config)

1. **Straight dive** - Using the `Move To Target` component with `Speed` **40m/s** on `Firestorm`. The meteor flies in a straight line to the spot the skill handed it, and stops exactly there.

2. **Detects the ground** - Using the `Skill Projectile` component with `Radius` **0.5m**, `Layer Mask` set to **Everything** and `Query Options` set to **Hit Statics**, **Hit Kinematics** and **Hit Dynamics**. Every frame the component sweeps a sphere of that radius along the whole path the projectile moved, so even a fast projectile can't skip past a target.

3. **Bursts on the ground** - Using the `Skill Projectile` component with `Config` set to `Firestorm-Projectile`, and only `Hit Statics` and `Destroy On Static Hit` enabled. The meteor bursts when it touches the ground at the end of its dive, and players in its path don't stop it. `Lifetime` **1s** with `Hit On Expire` enabled is a fallback: without any ground to touch, the meteor bursts on the spot after 1 second.

4. **2000 damage around the spot** - Using a `Damage` effect of **2000** in the `On Hit Effects` of `Firestorm-Projectile`, and an `Enemies In Circle` target of `Radius` **3m** as its `Target`. Every enemy within 3 meters of the spot takes the damage.

5. **Splits into embers** - Using a `Spawn Projectiles` effect, next in the same `On Hit Effects`, with `EmberEntityPrototype`, `Count` **3**, `Launch Speed` **10m/s** and `Launch Up Speed` **4m/s**. The three embers are spread evenly around the spot, 120° apart, with the first one continuing the meteor's direction, and are thrown up and outwards.

6. **Meteor visuals** - Using `Firestorm-VFX-Flight` inside the prefab, and a `VFX Projectile Impact` that spawns `Firestorm-VFX-Impact` where the meteor lands. A `VFX Camera Shake` component on `Firestorm-VFX-Impact` shakes the camera, less the farther away the impact is.

### III. Projectiles (Ember Entities + Projectile Config)

1. **Arcs through the air** - Using the `Ballistic` component on `Ember`. The ember starts with the velocity `Spawn Projectiles` gave it, and gravity pulls it down: it rises about 0.8 meters, then falls.

2. **Explodes after 0.5s** - Using the `Skill Projectile` component with `Config` set to `Ember-Projectile`, `Lifetime` **0.5s** and `Hit On Expire` enabled. After half a second the ember is 5 meters from the spot, outside the meteor's blast, and still about 1 meter up, so it always explodes in the air.

3. **Nothing stops it** - Using `Hit Statics` and `Hit Dynamics` disabled on the `Skill Projectile` component. Walls and players don't end the ember's flight early.

4. **200 damage around each ember** - Using a `Damage` effect of **200** in the `On Hit Effects` of `Ember-Projectile`, and an `Enemies In Circle` target of `Radius` **1m** as its `Target`.

5. **Ember visuals** - Using `Ember-VFX-Flight` inside the prefab, and a `VFX Projectile Impact` that spawns `Ember-VFX-Impact` where the ember explodes.

> **Watch out:** keep `Hit Dynamics` disabled on the meteor. Enabled, the first player in its path would end the dive above the spot.

## Play With It

- Set `Count` on the `Spawn Projectiles` effect to **8**. The meteor now bursts into eight embers, 45° apart.
- Set `Launch Speed` on the `Spawn Projectiles` effect to **14m/s**. The embers now explode 7 meters from the spot.
- Set `Lifetime` on the meteor's `Skill Projectile` component to **0.4s**. The meteor now bursts in mid-air, about 8 meters above the spot.

## Key Takeaways

- **`Lifetime` and `Hit On Expire`** - A projectile with a `Lifetime` is destroyed when that time runs out. With `Hit On Expire` enabled, it first hits where it is, running its `On Hit Effects` as if it had touched something there.
- **`Spawn Projectiles` Effect** - A custom Skill Effect that launches projectiles evenly around the impact point, each with its own config. Anything that runs effects can use it.
- **`Ballistic` Component** - A sample component that moves an entity by its velocity and lets gravity pull it down, for thrown objects.
- **`Move To Target` Component** - A sample component that flies an entity in a straight line to its target position, and stops there.
- **`On Spawn Effects`** - Effects that `Spawn Entity` runs on each entity right after spawning it, with the skill as their source. Here they hand the aimed spot to the meteor, so the meteor relies only on its own data.
- **`Aim Location` Target** - Returns the aimed spot, shifted by an offset measured in the caster's view.

---

Previous: [Chakram](../04.04-Chakram/Chakram-ReadMe.md) | Next: [Healing Font](../../05-Zones/05.01-HealingFont/HealingFont-ReadMe.md)
