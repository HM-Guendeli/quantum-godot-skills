# Firebomb

Toss a bomb high above your head. After a **0.32s** fuse it bursts, dealing **200 damage** to every enemy within **3 meters** and knocking them back.

- **Instant Cast**
- **3 Charges**
- **10s Recharge**
- **0.5s Cooldown**
- **Global Cooldown**

## What You'll Learn

- Let any entity run skills of its own with a **Skills** component.
- Spawn that entity from a skill with the **Spawn Entity** action.
- Give a skill several uses with **Charges**.

## Main Assets

- `Firebomb-Skill` - A `Skill Config` asset with the charges and the action that spawns the bomb **entity**.
- `Firebomb` - A prefab of the bomb entity. It carries the same `Skills` component as the players and has no visuals of its own.
- `Firebomb-Skill-Explosion` - A `Skill Config` asset with the fuse and the burst, run by the bomb itself.
- `Firebomb-VFX-Activated` - A prefab with the bomb toss and burst visual effect, spawned when the skill activates.

## How It's Done

### I. Skill

1. **Instant Cast** - `Activation Time` and `Duration` must be set to **0s**. The skill activates on the frame you trigger it. With a `Duration` of **0s**, it deactivates right after activating.

2. **3 Charges** - `Enable Charges` must be switched on first, which shows the charge fields. Then `Max Charges` must be set to **3**. The skill holds up to three uses and each cast spends one. `Initial Charges` **1** gives a newly spawned player one bomb to start with.

3. **10s Recharge** - `Recharge Time` must be set to **10s**. One charge comes back every 10 seconds, in the background.

4. **0.5s Cooldown** - `Cooldown` must be set to **0.5s**. It spaces the casts, so a full stock goes out as three separate bombs.

5. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

6. **Spawns the bomb** - Using a `Spawn Entity` action with `FirebombEntityPrototype` as its `Prototype`. The bomb entity spawns where you stand, and `Auto Destroy` disabled makes it live separately from the skill's activation cycle, so it stays after the skill deactivates.

7. **Bomb visual** - Using `Firebomb-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates. It tosses the bomb above your head and bursts it after **0.32s**, together with the fuse. A `VFX Camera Shake` component with a matching `Delay` shakes the camera on the burst.

> **Watch out:** the toss is only visual. The blast is measured from the bomb entity where you stood, and the visual burst is timed to **0.32s**, so it stops matching if `Activation Time` on `Firebomb-Skill-Explosion` changes.

### II. Bomb (Bomb Entity + Skill Config)

1. **Runs its own skill** - Using a `Skills` component with `Firebomb-Skill-Explosion` in its `Skills` list. Every skill in the list is added to the bomb when it spawns. The player prefabs use the same list for their skills.

2. **Triggers by itself** - `Auto Activate` must be enabled on `Firebomb-Skill-Explosion`. The bomb has no player to press a key, so the skill triggers on its own the moment it is added to the bomb.

3. **0.32s Fuse** - `Activation Time` on `Firebomb-Skill-Explosion` must be set to **0.32s**. The skill activates when the fuse runs out.

4. **Damage and knockback** - Using two `Apply Effect` actions on the `Activate` event of `Firebomb-Skill-Explosion`: a `Damage` effect of **200** and an `Apply Impulse` effect with `Magnitude` **12**, both with an `Enemies In Circle` target of `Radius` **3m** around the bomb. The bomb is owned by the player who threw it, and the `Enemies In Circle` target skips the bomb's owner, so the blast spares the thrower. The impulse pushes every enemy straight away from the bomb.

5. **Bomb cleanup** - Using the `Auto Despawn` component with `Time` **0.5s**. The spent bomb disappears **0.5s** after it spawns.

## Play With It

- Set `Magnitude` on the `Apply Impulse` effect to **30**. Enemies fly much further from the blast.
- Set `Initial Charges` on `Firebomb-Skill` to **3**. Players now spawn with a full stock of bombs.

## Key Takeaways

- **Entity with Skills** - Any entity can carry a `Skills` component and run skills of its own, such as a bomb, a trap or a turret. Its skills use the same timing, actions and targets as a player's.
- **`Auto Activate`** - Triggers a skill by itself when it is added to an entity. It's how an entity with no player input starts its skills.
- **`Spawn Entity` Action** - Creates an entity from a prototype. The entity is owned by the player whose skill spawned it, and records that skill as its source.
- **Charges** - A stock of uses that refills one charge at a time, independently of the Cooldown.

---

Previous: [Guard](../../01-Basics/01.03-Guard/Guard-ReadMe.md) | Next: [Riposte](../02.02-Riposte/Riposte-ReadMe.md)
