# Toxic Cloud

Leave a cloud of poison on a spot up to **12 meters** away. Anyone standing in it takes **180 damage** every second, and the poison lifts the moment they leave.

- **1s Cast Time**
- **20s Cooldown**
- **Global Cooldown**
- **Costs 200 Energy**
- **12m Range**
- **Lasts 8s**

## What You'll Learn

- Place a zone with the **Spawn Entity** action.
- Let a zone's aura do the damage for exactly as long as a player stays inside.

## Main Assets

- `ToxicCloud-Skill` - A `Skill Config` asset with the energy cost and the action that places the cloud **zone**.
- `ToxicCloud` - A prefab of the cloud entity.
- `ToxicCloud-Zone` - A `Skill Zone Config` asset that adds the poison **aura** on enter and removes it on exit.
- `ToxicCloud-Aura` - An `Aura Config` asset with the poison's damage.
- `ToxicCloud-VFX` - A prefab with the cloud visual effect, part of the cloud entity.

## How It's Done

### I. Skill

1. **1s Cast Time** - `Activation Time` must be set to **1s** and `Duration` to **0s**. The skill activates 1 second after you trigger it, and with a `Duration` of **0s** it deactivates right after activating.

2. **20s Cooldown** - `Cooldown` must be set to **20s**. The skill is ready again 20 seconds after it activates.

3. **Global Cooldown** - `Use Global Cooldown` must be enabled. Triggering the skill also starts the **0.5s** Global Cooldown shared by every skill that uses it.

4. **Costs 200 Energy** - Using a `Has Energy` condition of **200**, required only on trigger, and an `Apply Effect` action on the `Activate` event with a `Modify Energy` effect of **-200**.

5. **12m Range** - Using an `Aim Range` condition with `Range` **12m**, required only on trigger. Pressing the key shows a circle under the mouse, and clicking stores the spot in the skill's `Skill Aim` data. A spot too far away is refused.

6. **Places the cloud** - Using a `Spawn Entity` action with `ToxicCloudEntityPrototype` as its `Prototype` and an `Aim Location` target as `Locations`. The cloud appears exactly on the chosen spot, and `Auto Destroy` disabled makes it live separately from the skill's activation cycle, so it stays after the skill deactivates.

### II. Zone (Toxic Cloud Entity + Zone Config)

1. **Runs the zone** - Using the `Skill Zone` component with `Config` set to `ToxicCloud-Zone`.

2. **3m Radius** - Using a sphere collider of **3m** with `Is Trigger` enabled on the prefab's `Quantum Entity Prototype`. A trigger collider doesn't block movement, and the `Skill Zone` component checks every frame which entities overlap it.

3. **Lasts 8s** - Using the `Auto Despawn` component with `Time` **8s** on the prefab. When the cloud despawns, the zone runs its `On Exit Effects` for everyone still inside.

4. **Poison aura added on enter** - Using an `Add Aura` effect pointed at `ToxicCloud-Aura` in the `On Enter Effects` of `ToxicCloud-Zone`, with `Instigator Policy` set to `Source`. The poison records this cloud as its **Instigator**. The cloud is owned by the player whose skill placed it, so the poison's damage counts as theirs.

5. **Poison aura removed on exit** - Using a `Remove Aura` effect pointed at `ToxicCloud-Aura` in the `On Exit Effects` of `ToxicCloud-Zone`, with `Instigator Policy` set to `Source`, the same as the `Add Aura` effect. It removes only the poison this cloud gave, so a player standing in two clouds keeps the other one's poison.

6. **Cloud visual** - Using `ToxicCloud-VFX` inside the prefab.

### III. Aura

1. **Lasts while inside** - `Duration` must be set to **-1** (infinite), so the poison stays until the zone removes it.

2. **180 damage every second** - Using `Enable Ticking` switched on with `Tick Interval` **1s**, and a `Damage` effect of **180** in the `On Tick Effects` of `ToxicCloud-Aura`. The first tick happens the moment the player steps in.

3. **Poison visual** - Using `Blight-VFX-Aura` in `View Objects`. The cloud shows Blight's poison visual on everyone inside.

## Play With It

- Set `Time` on the `Auto Despawn` component to **20s**. The cloud now lingers much longer.
- Set `Tick Interval` on `ToxicCloud-Aura` to **0.5s**. The cloud now damages twice as often.
- Set `Query Interval` on the `Skill Zone` component to **0.5s**. The cloud now checks who is inside twice per second, so the poison starts and lifts up to **0.5s** late.

## Key Takeaways

- **Spawned Zone** - A zone is an entity with a `Skill Zone` component, so a skill can place one with the `Spawn Entity` action.
- **Zone and Aura** - The zone adds the aura on enter and removes it on exit, so the poison lasts exactly as long as the player stays inside.
- **`Auto Despawn`** - A sample component that destroys its entity after a set time.

---

Previous: [Healing Font](../05.01-HealingFont/HealingFont-ReadMe.md) | Next: [Cinder Trail](../05.03-CinderTrail/CinderTrail-ReadMe.md)
