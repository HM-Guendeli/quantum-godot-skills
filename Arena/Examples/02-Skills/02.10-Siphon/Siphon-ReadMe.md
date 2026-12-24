# Siphon

Drain the nearest enemy within **5 meters**: steal **20 health** every **0.25 seconds** for as long as they stay within **7 meters** and your energy lasts.

- **Instant Cast**
- **Channel Until Broken**
- **20s Cooldown**
- **Global Cooldown**
- **Costs 25 Energy per Tick**

## What You'll Learn

- Write a custom **Skill Action** and **Skill Condition** in C#.
- Keep data for one skill run with **Has Persistent Data**.

## Main Assets

- `Siphon-Skill` - A `Skill Config` asset with the link, its conditions and the drain.
- `SiphonAction` - A custom Skill Action script that picks the victim, drains it and heals the caster.
- `IsSiphonTargetInRangeCondition` - A custom Skill Condition script that checks the stored victim.
- `SiphonData.qtn` - A component that stores the victim and the amount drained.
- `Siphon-VFX-Activated` - A prefab with the tether visual effect, shown while the skill is active.
- `Siphon-VFX-Deactivated` - A prefab with the break visual effect, spawned when the skill deactivates.

## How It's Done

1. **Instant Cast** - `Activation Time` must be set to **0s**. The skill activates on the frame you trigger it.

2. **Channel Until Broken** - `Duration` must be set to **-1** (infinite), and with `Enable Ticking` switched on, `Tick Interval` to **0.25s**. The skill stays active until one of its conditions fails, ticking four times a second.

3. **20s Cooldown** - `Cooldown` must be set to **20s**. The skill is ready again 20 seconds after it activates.

4. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

5. **Costs 25 Energy per Tick** - Using an `Apply Effect` action on the `Tick` event with a `Modify Energy` effect of **-25**, and a `Has Energy` condition of **25**, required on trigger and while active. The skill deactivates once your energy drops below 10.

6. **Needs a victim in reach** - Using a `Has Target` condition with a `Closest Enemy` target of `Radius` **5m**, required only on trigger. The skill triggers only when the query finds an enemy.

7. **Remembers the victim** - Using `Has Persistent Data` enabled, so the skill run gets its own data entity. When the skill activates, the `Siphon` action stores the victim there in a `SiphonData` component.

8. **Drains 20 health every tick** - Using the `Siphon` action with `Damage Per Tick` **20**. It damages the stored victim by 20 and heals the caster by the health actually taken.

9. **Breaks when the victim dies or escapes** - Using the `Is Siphon Target In Range` condition with `Radius` **7m**, required only while active. It checks the stored victim every frame and deactivates the skill once they die or move more than 7 meters away. The 2 meters on top of the **5m** trigger range give the victim room to move before the link breaks.

10. **Tether and break visuals** - Using `Siphon-VFX-Activated` and `Siphon-VFX-Deactivated` in `View Objects`: the tether while the link holds, the break when it ends.

## Play With It

- Set `Damage Per Tick` on the `Siphon` action to **60**. The drain now outpaces most healing.

## Key Takeaways

- **Custom Skill Action** - A C# class that overrides `Activate`, `Tick` and the other event methods, used in a Skill Config like any built-in action.
- **Custom Skill Condition** - A C# class that returns whether the skill may proceed.
- **`Has Persistent Data`** - Gives each skill run its own data entity to store components on.

---

Previous: [Execute](../02.09-Execute/Execute-ReadMe.md) | Next: [Iron Skin](../../03-Auras/03.01-IronSkin/IronSkin-ReadMe.md)
