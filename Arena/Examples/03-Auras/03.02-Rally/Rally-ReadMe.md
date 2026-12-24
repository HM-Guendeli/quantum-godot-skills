# Rally

A war cry that grants **15%** more damage for **15 seconds** to you and the **2** nearest players within **6 meters**.

- **Instant Cast**
- **30s Cooldown**
- **Global Cooldown**
- **Lasts 15s**

## What You'll Learn

- Always include the caster while limiting everyone else, by combining Skill Targets with the **Composite** target.
- Buff a whole group of players with one **Aura Config**.

## Main Assets

- `Rally-Skill` - A `Skill Config` asset that applies the war cry **aura** to you and the 2 nearest players.
- `Rally-Aura` - An `Aura Config` asset with the damage bonus and its duration.
- `PlayersInCircleTarget` - A custom Skill Target script that finds living players around the caster.
- `Rally-VFX-Activated` - A prefab with the war cry visual effect, spawned when the skill activates.
- `Rally-VFX-Aura` - A prefab with the buff visual effect, shown on every player who carries the aura.

## How It's Done

### I. Skill

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **30s Cooldown** - `Cooldown` must be set to **30s**. The skill is ready again 30 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **You and the 2 nearest players** - Using a `Composite` target with two Skill Targets: a `Self Entity` target, and a `Players In Circle` target of `Radius` **6m** with `Ignore Self` enabled and `Max Targets` **2**. It returns everyone either target finds. The split keeps the caster out of the limit: you stand at the center of your own circle, so a single circle would spend one of its 2 slots on you. Here the `Self Entity` target always returns the caster, and both circle slots go to the 2 nearest other players.

5. **Applied to everyone found** - Using an `Apply Effect` action on the `Activate` event with an `Add Aura` effect pointed at `Rally-Aura` and the `Composite` target above. Every player found receives an aura of their own, with its own timer.

6. **Credited to the caster** - Using `Instigator Policy` set to `Source Entity` on the `Add Aura` effect. Every copy of the aura records the player who cast Rally as its **Instigator**, whoever carries it.

7. **War cry visual** - Using `Rally-VFX-Activated` in `View Objects`. It is planted in front of the caster when the skill activates and stays where it was planted.

### II. Aura

1. **Lasts 15s** - `Duration` must be set to **15s**. Each aura deactivates on its own 15 seconds after it is applied.

2. **15% more damage dealt** - Using a `Modify Combat` effect with `Damage Bonus` **+0.15** in the `On Activate Effects` of `Rally-Aura`, and the exact inverse in its `On Deactivate Effects`.

3. **Buff visual** - Using `Rally-VFX-Aura` in `View Objects`. It stays on each player while their aura lasts.

## Play With It

- Set `Max Targets` on the `Players In Circle` target to **0**. Rally now buffs you and every player within 6 meters.
- Remove the `Self Entity` target from the `Composite` target. Rally now buffs only the 2 nearest other players.
- Set `Radius` on the `Players In Circle` target to **15m**. Rally now finds its 2 players across most of the arena.

## Key Takeaways

- **`Composite` Target** - Runs several Skill Targets and returns everyone they find together. Use it to guarantee one part of the result, such as the caster, while another part stays limited by `Max Targets`.
- **One Config, Many Aura Instances on Targets** - Every entity that receives an aura carries its own copy, with its own timer.
- **`Players In Circle` Target** - A custom Skill Target that keeps living players only, so training dummies stay out of the war cry.

---

Previous: [Iron Skin](../03.01-IronSkin/IronSkin-ReadMe.md) | Next: [Blight](../03.03-Blight/Blight-ReadMe.md)
