# Bulwark Stance

A defensive stance you hold until you switch: **12%** less damage taken and **10%** less damage dealt.

- **Stance**
- **1s Cooldown**
- **Ignores Global Cooldown**

## What You'll Learn

- Let only one skill of a kind be active with a **Group**.
- Replace the active skill of a group with **Group Takeover**.

## Main Assets

- `BulwarkStance-Skill` - A `Skill Config` asset with the stance's group and combat modifiers.
- `BulwarkStance-VFX-Activated` - A prefab with the stance visual effect, spawned when the skill activates.

## How It's Done

1. **Stance** - `Activation Time` must be set to **0s** and `Duration` to **-1** (infinite). The skill activates on the frame you trigger it and stays active until something deactivates it.

2. **1s Cooldown** - `Cooldown` must be set to **1s**. It prevents a player from flickering between stances.

3. **Ignores Global Cooldown** - `Use Global Cooldown` must be disabled, so switching stance leaves your attacks ready.

4. **One stance at a time** - Using `Enable Groups` switched on and `Group` set to `Stance`. Skills in one group share a single slot, so only one of them is active at a time.

5. **Switching replaces the old stance** - Using `Group Takeover` enabled. Activating this stance deactivates the stance that holds the slot.

6. **Less damage taken and dealt** - Using an `Apply Effect` action on the `Activate` event with a `Modify Combat` effect of `Damage Bonus` **-0.1** and `Damage Reduction` **+0.12**, and a `Self Entity` target.

7. **Modifiers removed on switch** - Using a second `Apply Effect` action on the `Deactivate` event with the exact inverse. The stance removes its own modifiers when another stance takes over.

8. **Stance visual** - Using `BulwarkStance-VFX-Activated` in `View Objects`. The view spawns it each time the stance activates.

> **Watch out:** takeover deactivates the old stance, and its actions on the `Deactivate` event are what remove its modifiers. Every stance needs the inverse on the `Deactivate` event.

## Play With It

- Set `Damage Reduction` on the `Modify Combat` effect to **+0.5** on the `Activate` event and **-0.5** on the `Deactivate` event. Enemies now do half damage to you.
- Disable `Group Takeover` on `BulwarkStance-Skill`. While another stance is active, this one is now blocked.

## Key Takeaways

- **Group** - A slot shared by several skills: only one of them is active at a time.
- **`Group Takeover`** - Decides whether a newcomer replaces the active skill of its group or waits for the slot to free up.

---

Previous: [Second Wind](../02.05-SecondWind/SecondWind-ReadMe.md) | Next: [Fury Stance](../02.06-FuryStance/FuryStance-ReadMe.md)
