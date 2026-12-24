# Second Wind

A passive that restores **3 energy** every **0.5 seconds**, all match long.

- **Passive**
- **Ticks Every 0.5s**
- **Ignores Global Cooldown**

## What You'll Learn

- Start a skill on its own with **Auto Activate**.
- Keep a skill active with an infinite **Duration**.
- Repeat logic on the **Tick** event with a custom **Tick Interval**.

## Main Assets

- `SecondWind-Skill` - A `Skill Config` asset with the passive energy regeneration.
- `SecondWind-VFX-Activated` - A prefab with the passive visual effect, shown while the skill is active.

## How It's Done

1. **Passive** - `Auto Activate` must be enabled and `Duration` set to **-1** (infinite). The skill activates as soon as a player receives it and stays active for the player's whole life.

2. **Ticks Every 0.5s** - `Enable Ticking` must be switched on first, which shows the tick fields. Then `Tick Interval` must be set to **0.5s**. The first tick happens the moment the skill activates, then one follows every half second.

3. **Ignores Global Cooldown** - `Use Global Cooldown` must be disabled, so the passive stays out of the Global Cooldown.

4. **Energy every tick** - Using an `Apply Effect` action with `Phase` set to `Tick`, a `Modify Energy` effect of **+3** and a `Self Entity` target.

5. **Passive visual** - Using `SecondWind-VFX-Activated` in `View Objects`. It appears when the passive activates and stays while it is active.

> **Watch out:** the `Tick` event is what repeats the effect. The same action on the `Activate` event would run once, when the passive starts.

## Play With It

- Set `Tick Interval` on `SecondWind-Skill` to **0.1s**. Energy now comes back five times faster.

## Key Takeaways

- **`Auto Activate`** - Activates a skill as soon as an entity receives it.
- **Infinite Duration** - Any negative `Duration` keeps a skill active until something deactivates it.
- **`Tick` Event and `Tick Interval`** - The `Tick` event repeats a skill's logic at the rate set by `Tick Interval`, for as long as the skill is active.

---

Previous: [Blink](../02.04-Blink/Blink-ReadMe.md) | Next: [Bulwark Stance](../02.06-BulwarkStance/BulwarkStance-ReadMe.md)
