# Burst

A burst of **200 damage**, after which the target stays **Bursted** for **3 seconds**. Every further burst while Bursted deals no damage and resets the Bursted state to a full 3 seconds.

- **Lasts 3s**
- **One Burst at a Time**

## What You'll Learn

- Package an effect as an aura, so anything able to apply an aura can deliver it.
- Turn an aura's lifetime into a window between two hits, using **Stacking** and **Duration Policy**.

## Main Assets

- `Burst-Aura` - An `Aura Config` asset that deals 200 damage when applied and keeps the target **Bursted** for 3s.
- `Burst-VFX-Aura` - A prefab spawned when the aura is applied and kept on the target while it is Bursted. It holds `Burst-VFX-Pop`.
- `Burst-VFX-Pop` - A prefab with the burst visual effect, played the moment the aura is applied.

## How It's Done

1. **Lasts 3s** - `Duration` must be set to **3s**. The aura deactivates on its own 3 seconds after it is applied.

2. **200 damage** - Using a `Damage` effect of **200** in the `On Activate Effects` of `Burst-Aura`. The damage lands once, the moment the aura activates.

3. **One Burst at a Time** - Using `Stack Policy` set to `Any` with `Max Stacks` **1**, and `Duration Policy` set to `Refresh`. A further burst from any player finds the running aura and only refreshes it, which runs `On Refresh Effects` instead of `On Activate Effects`, so the target takes no damage. `Refresh` resets the Bursted state to a full 3 seconds on every blocked burst, so the next burst lands only after 3 seconds without one.

4. **Burst visual** - Using `Burst-VFX-Aura` in `View Objects`. Its `Burst-VFX-Pop` plays the moment the aura is applied, and the prefab stays on the target while it is Bursted.

## Play With It

- Add an `Apply Effect` action with an `Add Aura` effect pointed at `Burst-Aura` to **any skill**. That skill now bursts its targets for 200 damage, and a target needs 3 seconds without a burst before the next one lands.
- Set `Duration Policy` on `Burst-Aura` to `Keep`. The target can now be burst again exactly 3 seconds after the first hit, however often it is hit in between.
- Set `Stack Policy` on `Burst-Aura` to `Instigator`. Each player now has a Burst of their own on the target, and their bursts land separately.

## Key Takeaways

- **Effect Package** - An aura can carry any effect, so anything able to apply an aura can deliver it: a skill, a projectile, a zone or another aura.
- **Once per Aura** - `On Activate Effects` run once per aura. Applying the same aura again while it runs only refreshes it and runs its `On Refresh Effects`.
- **`Duration Policy`** - Decides what a refresh does to the timer: `Keep` leaves it, `Refresh` restarts it from the full `Duration`, `Override` sets the remaining time to `Duration` even when that is shorter, and `Extend` adds `Duration Extension`, up to `Max Duration` when one is set.

---

Previous: [Contagion](../03.06-Contagion/Contagion-ReadMe.md) | Next: [Fireball](../../04-Projectiles/04.01-Fireball/Fireball-ReadMe.md)
