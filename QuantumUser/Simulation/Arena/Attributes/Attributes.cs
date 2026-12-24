using System;
using Photon.Deterministic;

namespace Quantum
{
    public unsafe partial struct Attributes
    {
        public bool IsAlive    => CurrentHealth > 0;
        public bool HasEnergy  => CurrentEnergy > 0;
        public bool IsInCombat => OutOfCombatTime < OutOfCombatDelay;

        internal void Reset()
        {
            CurrentHealth          = MaxHealth;
            CurrentEnergy          = MaxEnergy;
            EnergyRegenerationTime = default;
            OutOfCombatTime        = OutOfCombatDelay;
            IsInvincible           = false;
        }

        internal void EnterCombat()
        {
            OutOfCombatTime = default;
        }

        internal void Damage(Frame frame, SourceRef source, FP amount)
        {
            if (amount <= 0 || IsAlive == false)
                return;

            EnterCombat();

            amount = FPMath.Max(FP._0, amount * (FP._1 - DamageReduction));

            FP applied = IsInvincible ? FP._0 : FPMath.Min(amount, CurrentHealth);

            CurrentHealth = FPMath.Clamp(CurrentHealth - applied, FP._0, MaxHealth);

            EntityRef owner = GetDamageOwner(frame, source);

            frame.Events.Damage(Entity, source, owner, amount, applied);

            if (IsAlive == false)
            {
                frame.Events.Death(Entity, source, owner);
                frame.Signals.Death(Entity, source, owner);
            }
        }

        internal void Heal(Frame frame, SourceRef source, FP amount)
        {
            if (amount <= 0 || IsAlive == false)
                return;

            FP applied = FPMath.Clamp(MaxHealth - CurrentHealth, FP._0, amount);

            CurrentHealth = FPMath.Clamp(CurrentHealth + applied, FP._0, MaxHealth);

            frame.Events.Heal(Entity, source, GetDamageOwner(frame, source), amount, applied);
        }

        internal void Update(Frame frame)
        {
            OutOfCombatTime = FPMath.Min(OutOfCombatTime + frame.DeltaTime, OutOfCombatDelay);

            FP regeneration = IsInCombat ? EnergyRegeneration : EnergyRegeneration * FPMath.Max(FP._1, OutOfCombatRegenerationMultiplier);
            if (regeneration <= 0 || IsAlive == false || CurrentEnergy >= MaxEnergy)
            {
                EnergyRegenerationTime = default;
                return;
            }

            FP interval = FP._1 / regeneration;

            EnergyRegenerationTime += frame.DeltaTime;

            while (EnergyRegenerationTime >= interval && CurrentEnergy < MaxEnergy)
            {
                EnergyRegenerationTime -= interval;
                AddEnergy(1);
            }
        }

        internal void AddEnergy(int amount)
        {
            if (IsAlive == false)
                return;

            CurrentEnergy = Math.Clamp(CurrentEnergy + amount, 0, MaxEnergy);
        }

        internal void SpendEnergy(int amount)
        {
            if (amount <= 0 || IsAlive == false)
                return;

            EnterCombat();

            CurrentEnergy = Math.Clamp(CurrentEnergy - amount, 0, MaxEnergy);
        }

        private static EntityRef GetDamageOwner(Frame frame, SourceRef source)
        {
            SourceRef instigator = source.GetInstigator(frame);
            if (instigator.IsValid == false)
            {
                instigator = source;
            }

            if (instigator.TryGetRootOwner(frame, out SourceRef rootOwner))
                return rootOwner.Entity;

            return instigator.Entity;
        }
    }
}
