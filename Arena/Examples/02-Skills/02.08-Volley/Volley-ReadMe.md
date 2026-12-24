# Volley

Pick a spot up to **12 meters** away, then rain arrows on it for **2 seconds**: **290 damage** every **0.5 seconds** to every enemy who stood in the **3 meter** circle when the rain began.

- **0.5s Cast Time**
- **Lasts 2s**
- **20s Cooldown**
- **Global Cooldown**
- **Costs 250 Energy**
- **12m Range**

## What You'll Learn

- Aim a skill at a point with the **Skill Aim** component and the **Aim Range** condition.
- Remember targets across ticks with the **Cache Targets** action and the **Cached Targets** target.

## Main Assets

- `Volley-Skill` - A `Skill Config` asset with the range check, the snapshot and the repeated strike.
- `Volley-VFX-Triggered` - A prefab with the target marker, placed on the chosen spot when the skill triggers.
- `Volley-VFX-Activated` - A prefab with the arrow rain, placed on the chosen spot when the skill activates.

## How It's Done

1. **0.5s Cast Time** - `Activation Time` must be set to **0.5s**. The skill activates half a second after you trigger it.

2. **Lasts 2s** - `Duration` must be set to **2s**, and with `Enable Ticking` switched on, `Tick Interval` to **0.5s**. The skill stays active for two seconds and ticks every half second.

3. **20s Cooldown** - `Cooldown` must be set to **20s**. The skill is ready again 20 seconds after it activates.

4. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

5. **Costs 250 Energy** - Using a `Has Energy` condition of **250** and an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-250**.

6. **Aimed at a spot** - Pressing the key shows a circle under the mouse. Clicking sends an `ActivateSkillCommand` with the spot, and `PlayerSystem` stores it in the skill's `Skill Aim` data before activating the skill.

7. **12m Range** - Using an `Aim Range` condition with `Range` **12m**, required only on trigger. A spot that is too far away is refused, and the view reads the same range to colour the circle green or red.

8. **Victims chosen at the start** - Using a `Cache Targets` action on the `Activate` event with an `Enemies In Aim Circle` target of `Radius` **3m**. It searches once, around the stored spot, and remembers who it found.

9. **Damage every tick** - Using an `Apply Effect` action on the `Tick` event with a `Damage` effect of **290** and a `Cached Targets` target, which returns the remembered enemies. Everyone caught at the start keeps taking damage, even while running.

10. **Marker and rain visuals** - Using `Volley-VFX-Triggered` and `Volley-VFX-Activated` in `View Objects`. Both carry a `VFX Aim Point`, which moves them onto the chosen spot.

> **Watch out:** a `Cached Targets` target reads the snapshot taken by a `Cache Targets` action of the same skill. Without that action it finds nobody, and the skill deals no damage.

## Play With It

- Replace the tick's `Cached Targets` target with an `Enemies In Aim Circle` target of `Radius` **3m**. The rain now hits whoever stands in the circle on each tick.

## Key Takeaways

- **`Skill Aim`** - A component on the skill's data entity holding the point the player aimed at. Each aimed skill keeps its own.
- **`Aim Range` Condition** - Refuses a skill when the aimed point is out of range.
- **`Cache Targets` Action and `Cached Targets` Target** - Take a snapshot of targets once and reuse it for the rest of the skill.

---

Previous: [Flame Lance](../02.07-FlameLance/FlameLance-ReadMe.md) | Next: [Battle Trance](../02.09-BattleTrance/BattleTrance-ReadMe.md)
