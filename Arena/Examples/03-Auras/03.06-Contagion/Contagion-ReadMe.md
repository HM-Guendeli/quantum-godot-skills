# Contagion

A spreading plague on the nearest enemy within **5 meters**. The victim takes **45 damage** every **2 seconds** for **6 seconds**, and every tick adds a stack of Blight to every other enemy within **2.5 meters** of them.

- **1.5s Cast Time**
- **20s Cooldown**
- **Global Cooldown**
- **Costs 350 Energy**
- **Lasts 6s**

## What You'll Learn

- Apply an aura from another aura's tick with the **Spread Aura** effect.
- Keep the credit with the caster through a chain of auras with **Instigator Policy**.

## Main Assets

- `Contagion-Skill` - A `Skill Config` asset with the energy cost and the action that applies the plague **aura** to the closest enemy.
- `Contagion-Aura` - An `Aura Config` asset with the plague's damage and the Blight **aura** it spreads.
- `SpreadAuraEffect` - A custom Skill Effect script that applies its own effects to everyone its Skill Target finds.
- `Contagion-VFX-Activated` - A prefab with the skill visual effect, spawned when the skill activates.
- `Contagion-VFX-Aura` - A prefab with the plague visual effect, shown on the victim while the aura lasts.

## How It's Done

### I. Skill

1. **1.5s Cast Time** - `Activation Time` must be set to **1.5s** and `Duration` to **0s**. The skill activates 1.5 seconds after you trigger it, and with a `Duration` of **0s** it deactivates right after activating.

2. **Stand still to cast** - Using an `Is Stationary` condition with `Max Speed` **0.1**, required on trigger and while activating. Moving refuses the press, and moving during the cast interrupts it.

3. **20s Cooldown** - `Cooldown` must be set to **20s**. The skill is ready again 20 seconds after it activates.

4. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

5. **Costs 350 Energy** - Using a `Has Energy` condition of **350**, required only on trigger, and an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-350**.

6. **Applied to the closest enemy** - Using an `Apply Effect` action on the `Activate` event with an `Add Aura` effect pointed at `Contagion-Aura` and a `Closest Enemy` target of `Radius` **5m**.

7. **Credited to the caster** - Using `Instigator Policy` set to `Source Entity` on the `Add Aura` effect. The plague records the player who cast Contagion as its **Instigator**.

8. **Skill visual** - Using `Contagion-VFX-Activated` in `View Objects`. The view spawns it each time the skill activates.

### II. Aura

1. **Lasts 6s** - `Duration` must be set to **6s**, and with `Enable Ticking` switched on, `Tick Interval` to **2s**. The first tick happens the moment the aura is applied, then one follows every 2 seconds: four ticks in total.

2. **Damage every tick** - Using a `Damage` effect of **45** in the `On Tick Effects` of `Contagion-Aura`.

3. **Spreads Blight** - Using a `Spread Aura` effect, next in the `On Tick Effects` of `Contagion-Aura`, with an `Enemies In Circle` target of `Radius` **2.5m** as its `Target` and an `Add Aura` effect pointed at `Blight-Aura` in its `Effects`. Every tick adds a stack of Blight to every other enemy within 2.5 meters of the victim. The circle is searched from the plague, which is owned by the victim who carries it, so the victim is left out. The player who cast the plague is removed from the list as well.

4. **Blight credited to the caster** - Using `Instigator Policy` set to `Instigator Entity` on that `Add Aura` effect. The source at that moment is the plague, carried by the victim. `Instigator Entity` looks through it to the player who cast Contagion, so every Blight stack is credited to them and joins their other Blight stacks.

5. **Plague visual** - Using `Contagion-VFX-Aura` in `View Objects`. It stays on the victim while the aura lasts.

## Play With It

- Set `Radius` on the `Enemies In Circle` target of the `Spread Aura` effect to **6m**. The plague now reaches enemies across a wide area.
- Set `Tick Interval` on `Contagion-Aura` to **1s**. The plague now damages and spreads every second.

## Key Takeaways

- **`Spread Aura` Effect** - A custom Skill Effect that runs its own effects on everyone its Skill Target finds around the aura's carrier.
- **Effects in a Chain** - An aura's tick can apply another aura, exactly as a skill does.
- **`Instigator Entity`** - An `Instigator Policy` that records the player behind the source, so the credit survives a chain of auras.

---

Previous: [Empower](../03.05-Empower/Empower-ReadMe.md) | Next: [Burst](../03.07-Burst/Burst-ReadMe.md)
