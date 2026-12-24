# Blink

Vanish and reappear **5 meters** ahead along your aim, or right in front of the first wall or player in the way.

- **Instant Cast**
- **10s Cooldown**
- **Global Cooldown**

## What You'll Learn

- Use a **Skill Target** that returns a position.
- Move an entity with the **Teleport** effect.

## Main Assets

- `Blink-Skill` - A `Skill Config` asset with the teleport and its destination.
- `Blink-VFX-Triggered` - A prefab with the vanish visual effect, left where you stood when the skill triggers.
- `Blink-VFX-Activated` - A prefab with the arrival visual effect, spawned when the skill activates.

## How It's Done

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **10s Cooldown** - `Cooldown` must be set to **10s**. The skill is ready again 10 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Teleport** - Using an `Apply Effect` action on the `Activate` event with a `Teleport` effect and a `Self Entity` target, so the caster is the one who moves.

5. **5m along your aim** - Using an `Aim Position` target with `Distance` **5m** as the teleport's `Destination`. It returns the point five meters along your aim.

6. **Stops in front of walls and players** - `Check Collisions` must be enabled on the `Aim Position` target. It sweeps a slightly smaller copy of your collider along your aim and returns the point just before the first wall or player it touches, so you land in front of it.

7. **Vanish and arrival visuals** - Using `Blink-VFX-Triggered` and `Blink-VFX-Activated` in `View Objects`. The first has `Spawn Event` set to `Triggered` on its `Skill View Object` component, so it spawns the moment you trigger the skill and stays where you vanished. The second has `Attach To Owner` enabled, so it stays attached to you where you reappear.

## Play With It

- Set `Distance` on the `Aim Position` target to **15m**. Blink now crosses most of the arena.
- Disable `Check Collisions` on the `Aim Position` target. Blink now always moves the full distance and can take you through walls and players.
- Replace the `Self Entity` target of the teleport's `Apply Effect` action with a `Closest Enemy` target. Blink now pulls the nearest enemy to the spot in front of you.

## Key Takeaways

- **Position Targets** - A Skill Target can return points in space as well as entities.
- **`Teleport` Effect** - Moves its targets to the position its own `Destination` target returns.

---

Previous: [Dash](../02.03-Dash/Dash-ReadMe.md) | Next: [Second Wind](../02.05-SecondWind/SecondWind-ReadMe.md)
