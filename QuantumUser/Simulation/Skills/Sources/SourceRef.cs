namespace Quantum
{
    using System;
    using Quantum.Addons.Skills;

    /// <summary>
    /// Reference to a source: an entity, a skill, an aura or a static collider.
    /// </summary>
    /// <remarks>
    /// Sources form an ownership chain. A skill or an aura is owned by its entity, an entity is owned by the owner stored in its <see cref="SourceLink"/> component.
    /// The instigator is the source credited with the effect, for example the skill that spawned the projectile which applies the effect.
    /// An ownership chain must not contain a loop. <see cref="SourceRef.LinkTo(Frame, EntityRef)"/> never creates one.
    /// </remarks>
    public unsafe partial struct SourceRef : IEquatable<SourceRef>
    {
        /// <summary>
        /// Default reference, not set.
        /// </summary>
        public static readonly SourceRef None = default;

        /// <summary>
        /// Type of the referenced object.
        /// </summary>
        public ESourceType Type => (ESourceType)_field_used_;

        /// <summary>
        /// True if the reference holds an object of any type.
        /// </summary>
        public bool IsSet => _field_used_ != default;

        /// <summary>
        /// True if the reference points to an entity.
        /// </summary>
        public bool IsEntity => _field_used_ == RAWSREN;

        /// <summary>
        /// True if the reference points to a skill.
        /// </summary>
        public bool IsSkill => _field_used_ == RAWSRSK;

        /// <summary>
        /// True if the reference points to an aura.
        /// </summary>
        public bool IsAura => _field_used_ == RAWSRAU;

        /// <summary>
        /// True if the reference points to a static collider.
        /// </summary>
        public bool IsStaticCollider => _field_used_ == RAWSRSC;

        /// <summary>
        /// True if the held reference is valid. The referenced object may no longer exist.
        /// </summary>
        public bool IsValid
        {
            get
            {
                switch (_field_used_)
                {
                    case RAWSREN: return _RawSREN.Entity.IsValid;
                    case RAWSRSK: return _RawSRSK.Skill.IsValid;
                    case RAWSRAU: return _RawSRAU.Aura.IsValid;
                    case RAWSRSC: return _RawSRSC.Map.IsValid && _RawSRSC.ColliderIndex >= 0;
                    default:      return false;
                }
            }
        }

        /// <summary>
        /// Entity of the source: the referenced entity, or the owner of the referenced skill or aura. Invalid for static colliders.
        /// </summary>
        public EntityRef Entity
        {
            get
            {
                switch (_field_used_)
                {
                    case RAWSREN: return _RawSREN.Entity;
                    case RAWSRSK: return _RawSRSK.Skill.Owner;
                    case RAWSRAU: return _RawSRAU.Aura.Owner;
                    default:      return default;
                }
            }
        }

        /// <summary>
        /// Referenced skill.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public SkillRef Skill
        {
            get
            {
                if (_field_used_ != RAWSRSK)
                    throw new InvalidCastException($"Type mismatch. Requested: {ESourceType.Skill}, actual type: {Type}");

                return _RawSRSK.Skill;
            }
        }

        /// <summary>
        /// Referenced aura.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public AuraRef Aura
        {
            get
            {
                if (_field_used_ != RAWSRAU)
                    throw new InvalidCastException($"Type mismatch. Requested: {ESourceType.Aura}, actual type: {Type}");

                return _RawSRAU.Aura;
            }
        }

        /// <summary>
        /// Index of the referenced static collider in its map.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public int StaticColliderIndex
        {
            get
            {
                if (_field_used_ != RAWSRSC)
                    throw new InvalidCastException($"Type mismatch. Requested: {ESourceType.StaticCollider}, actual type: {Type}");

                return _RawSRSC.ColliderIndex;
            }
        }

        /// <summary>
        /// Map asset the referenced static collider belongs to.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public AssetRef StaticColliderMap
        {
            get
            {
                if (_field_used_ != RAWSRSC)
                    throw new InvalidCastException($"Type mismatch. Requested: {ESourceType.StaticCollider}, actual type: {Type}");

                return _RawSRSC.Map;
            }
        }

        /// <summary>
        /// Creates a reference to an entity.
        /// </summary>
        /// <param name="entity">Referenced entity.</param>
        public SourceRef(EntityRef entity)
        {
            this            = default;
            _field_used_    = RAWSREN;
            _RawSREN.Entity = entity;
        }

        /// <summary>
        /// Creates a reference to a skill.
        /// </summary>
        /// <param name="skill">Referenced skill.</param>
        public SourceRef(SkillRef skill)
        {
            this           = default;
            _field_used_   = RAWSRSK;
            _RawSRSK.Skill = skill;
        }

        /// <summary>
        /// Creates a reference to an aura.
        /// </summary>
        /// <param name="aura">Referenced aura.</param>
        public SourceRef(AuraRef aura)
        {
            this          = default;
            _field_used_  = RAWSRAU;
            _RawSRAU.Aura = aura;
        }

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderData">Static collider data, for example from a physics callback. The collider belongs to the current map.</param>
        public SourceRef(Frame frame, StaticColliderData staticColliderData)
        {
            this                   = default;
            _field_used_           = RAWSRSC;
            _RawSRSC.Map           = frame.MapAssetRef.Id;
            _RawSRSC.ColliderIndex = staticColliderData.ColliderIndex;
        }

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the current map.</param>
        public SourceRef(Frame frame, int staticColliderIndex)
        {
            this                   = default;
            _field_used_           = RAWSRSC;
            _RawSRSC.Map           = frame.MapAssetRef.Id;
            _RawSRSC.ColliderIndex = staticColliderIndex;
        }

        /// <summary>
        /// Creates a reference to a static collider of the given map.
        /// </summary>
        /// <param name="map">Map asset the static collider belongs to.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the map.</param>
        public SourceRef(AssetRef map, int staticColliderIndex)
        {
            this                   = default;
            _field_used_           = RAWSRSC;
            _RawSRSC.Map           = map;
            _RawSRSC.ColliderIndex = staticColliderIndex;
        }

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderData">Static collider data, for example from a physics callback. The collider belongs to the current map.</param>
        /// <returns>Reference to the static collider.</returns>
        public static SourceRef StaticCollider(Frame frame, StaticColliderData staticColliderData) => new SourceRef(frame, staticColliderData);

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the current map.</param>
        /// <returns>Reference to the static collider.</returns>
        public static SourceRef StaticCollider(Frame frame, int staticColliderIndex) => new SourceRef(frame, staticColliderIndex);

        /// <summary>
        /// Creates a reference to a static collider of the given map.
        /// </summary>
        /// <param name="map">Map asset the static collider belongs to.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the map.</param>
        /// <returns>Reference to the static collider.</returns>
        public static SourceRef StaticCollider(AssetRef map, int staticColliderIndex) => new SourceRef(map, staticColliderIndex);

        /// <summary>
        /// Returns the owner of the source, or <see cref="None"/> if the source has no owner.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>Owner of the source, or <see cref="None"/>.</returns>
        public SourceRef GetOwner(Frame frame)
        {
            if (TryGetOwner(frame, out SourceRef owner))
                return owner;

            return SourceRef.None;
        }

        /// <summary>
        /// Gets the owner of the source. A skill or an aura is owned by its entity, an entity is owned by the owner stored in its <see cref="SourceLink"/> component.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Owner of the source.</param>
        /// <returns>True if the source has an owner.</returns>
        public bool TryGetOwner(Frame frame, out SourceRef owner)
        {
            switch (_field_used_)
            {
                case RAWSREN:
                    if (frame.Unsafe.TryGetPointer(_RawSREN.Entity, out SourceLink* entitySourceLink) && entitySourceLink->Owner.IsValid)
                    {
                        owner = entitySourceLink->Owner;
                        return true;
                    }
                    break;

                case RAWSRSK:
                    owner = _RawSRSK.Skill.Owner;
                    return true;

                case RAWSRAU:
                    owner = _RawSRAU.Aura.Owner;
                    return true;
            }

            owner = default;
            return false;
        }

        /// <summary>
        /// Returns the last owner in the ownership chain of the source, or <see cref="None"/> if the source has no owner.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>Last owner in the ownership chain, or <see cref="None"/>.</returns>
        /// <remarks>
        /// The ownership chain lookup is not guarded against loops, the method never returns if the chain contains one.
        /// Use <see cref="SourceRef.LinkTo(Frame, EntityRef)"/> to link entities safely as it never creates a loop.
        /// If you set the owner in <see cref="SourceLink"/> directly, make sure the chain contains no loop.
        /// </remarks>
        public SourceRef GetRootOwner(Frame frame)
        {
            if (TryGetRootOwner(frame, out SourceRef rootOwner))
                return rootOwner;

            return SourceRef.None;
        }

        /// <summary>
        /// Gets the last owner in the ownership chain of the source.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="rootOwner">Last owner in the chain.</param>
        /// <returns>True if the source has an owner.</returns>
        /// <remarks>
        /// The ownership chain lookup is not guarded against loops, the method never returns if the chain contains one.
        /// Use <see cref="SourceRef.LinkTo(Frame, EntityRef)"/> to link entities safely as it never creates a loop.
        /// If you set the owner in <see cref="SourceLink"/> directly, make sure the chain contains no loop.
        /// </remarks>
        public bool TryGetRootOwner(Frame frame, out SourceRef rootOwner)
        {
            if (TryGetOwner(frame, out rootOwner) == false)
                return false;

            while (rootOwner.TryGetOwner(frame, out SourceRef owner))
            {
                rootOwner = owner;
            }

            return true;
        }

        /// <summary>
        /// Gets a component from the closest source in the ownership chain whose entity has it.
        /// </summary>
        /// <typeparam name="T">Type of the component.</typeparam>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Source whose entity has the component.</param>
        /// <param name="component">Pointer to the component, or null if it was not found.</param>
        /// <param name="includeSelf">Starts the search at the entity of this source. Otherwise the search starts at its owner.</param>
        /// <returns>True if the component was found.</returns>
        /// <remarks>
        /// The ownership chain lookup is not guarded against loops, the method never returns if the chain contains one.
        /// Use <see cref="SourceRef.LinkTo(Frame, EntityRef)"/> to link entities safely as it never creates a loop.
        /// If you set the owner in <see cref="SourceLink"/> directly, make sure the chain contains no loop.
        /// </remarks>
        public bool TryGetComponentInOwner<T>(Frame frame, out SourceRef owner, out T* component, bool includeSelf = true) where T : unmanaged, IComponent
        {
            if (includeSelf && frame.Unsafe.TryGetPointer(Entity, out component))
            {
                owner = this;
                return true;
            }

            SourceRef current = this;

            while (current.TryGetOwner(frame, out owner))
            {
                if (frame.Unsafe.TryGetPointer(owner.Entity, out component))
                    return true;

                current = owner;
            }

            owner     = default;
            component = default;

            return false;
        }

        /// <summary>
        /// Returns whether the given target is part of the ownership chain of the source.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Owner to look for.</param>
        /// <returns>True if the target is one of the owners of the source.</returns>
        /// <remarks>
        /// The ownership chain lookup is not guarded against loops, the method never returns if the chain contains one.
        /// Use <see cref="SourceRef.LinkTo(Frame, EntityRef)"/> to link entities safely as it never creates a loop.
        /// If you set the owner in <see cref="SourceLink"/> directly, make sure the chain contains no loop.
        /// </remarks>
        public bool IsOwnedBy(Frame frame, TargetRef owner)
        {
            SourceRef current = this;

            while (current.TryGetOwner(frame, out SourceRef next))
            {
                if (owner == next)
                    return true;

                current = next;
            }

            return false;
        }

        /// <summary>
        /// Gets the referenced aura.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="aura">Pointer to the aura, or null if it was not found.</param>
        /// <returns>True if the reference points to an aura that exists.</returns>
        public bool TryGetAura(Frame frame, out Aura* aura)
        {
            if (_field_used_ == RAWSRAU && frame.Unsafe.TryGetPointer(_RawSRAU.Aura.Owner, out Auras* auras) && auras->TryGetAura(frame, _RawSRAU.Aura, out aura))
                return true;

            aura = default;
            return false;
        }

        /// <summary>
        /// Returns the instigator of the source.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>Instigator of the source.</returns>
        /// <remarks>
        /// The instigator of an aura is stored in the aura. The instigator of an entity or a skill is stored in the <see cref="SourceLink"/> component of the entity.
        /// A stored instigator is returned as it is, including <see cref="None"/>.
        /// A static collider, an entity or a skill without a <see cref="SourceLink"/>, and an aura that no longer exists are their own instigator.
        /// </remarks>
        public SourceRef GetInstigator(Frame frame)
        {
            switch (_field_used_)
            {
                case RAWSREN:
                    if (frame.Unsafe.TryGetPointer(_RawSREN.Entity, out SourceLink* entitySourceLink))
                        return entitySourceLink->Instigator;
                    break;

                case RAWSRSK:
                    if (frame.Unsafe.TryGetPointer(_RawSRSK.Skill.Owner, out SourceLink* skillSourceLink))
                        return skillSourceLink->Instigator;
                    break;

                case RAWSRAU:
                    if (frame.Unsafe.TryGetPointer(_RawSRAU.Aura.Owner, out Auras* auras) && auras->TryGetAura(frame, _RawSRAU.Aura, out Aura* aura))
                        return aura->Instigator;
                    break;
            }

            return this;
        }

        /// <summary>
        /// Links an entity to this source by adding or updating its <see cref="SourceLink"/> component. The entity gets the instigator of this source.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity to link, for example a spawned projectile.</param>
        /// <remarks>
        /// The link stores this source and the owner of the entity. The owner is the owner of this source, or this source itself if it is an entity without an owner.
        /// An entity never becomes its own owner. If the owner or one of its owners is the linked entity, the entity gets no owner.
        /// </remarks>
        public void LinkTo(Frame frame, EntityRef entity)
        {
            SourceRef owner      = GetLinkOwner(frame, entity);
            SourceRef instigator = GetInstigator(frame);

            if (frame.Unsafe.TryGetPointer(entity, out SourceLink* sourceLink))
            {
                sourceLink->Owner      = owner;
                sourceLink->Source     = this;
                sourceLink->Instigator = instigator;
            }
            else
            {
                frame.Add(entity, new SourceLink() { Owner = owner, Source = this, Instigator = instigator });
            }
        }

        /// <summary>
        /// Links an entity to this source by adding or updating its <see cref="SourceLink"/> component.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity to link, for example a spawned projectile.</param>
        /// <param name="instigatorPolicy">Selects the instigator stored in the link.</param>
        /// <remarks>
        /// The link stores this source and the owner of the entity. The owner is the owner of this source, or this source itself if it is an entity without an owner.
        /// An entity never becomes its own owner. If the owner or one of its owners is the linked entity, the entity gets no owner.
        /// </remarks>
        public void LinkTo(Frame frame, EntityRef entity, EInstigatorPolicy instigatorPolicy)
        {
            SourceRef owner      = GetLinkOwner(frame, entity);
            SourceRef instigator = instigatorPolicy.Resolve(frame, this, entity);

            if (frame.Unsafe.TryGetPointer(entity, out SourceLink* sourceLink))
            {
                sourceLink->Owner      = owner;
                sourceLink->Source     = this;
                sourceLink->Instigator = instigator;
            }
            else
            {
                frame.Add(entity, new SourceLink() { Owner = owner, Source = this, Instigator = instigator });
            }
        }

        /// <summary>
        /// Gets a target reference that holds the current transform of the source.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="transformTarget">Target reference that holds the current transform of the source.</param>
        /// <returns>True if the source has a transform.</returns>
        public bool ResolveTransform(Frame frame, out TargetRef transformTarget)
        {
            transformTarget = this;

            if (transformTarget.ResolveTransform(frame))
                return true;

            transformTarget = default;
            return false;
        }

        /// <summary>
        /// Returns whether both references point to the same object.
        /// </summary>
        /// <param name="other">Reference to compare with.</param>
        /// <returns>True if both references point to the same object.</returns>
        public bool Equals(SourceRef other)
        {
            if (_field_used_ != other._field_used_)
                return false;

            switch (_field_used_)
            {
                case RAWSREN: return _RawSREN.Entity == other._RawSREN.Entity;
                case RAWSRSK: return _RawSRSK.Skill  == other._RawSRSK.Skill;
                case RAWSRAU: return _RawSRAU.Aura   == other._RawSRAU.Aura;
                case RAWSRSC: return _RawSRSC.Map    == other._RawSRSC.Map && _RawSRSC.ColliderIndex == other._RawSRSC.ColliderIndex;
                default:      return true;
            }
        }

        /// <summary>
        /// Returns whether the reference points to the given entity. A skill or aura source never equals an entity, compare <see cref="Entity"/> to match its owner.
        /// </summary>
        /// <param name="entity">Entity to compare with.</param>
        /// <returns>True if the reference points to the given entity.</returns>
        public bool Equals(EntityRef entity)
        {
            return IsEntity && _RawSREN.Entity == entity;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is SourceRef other && Equals(other);
        }

        /// <summary>
        /// Returns whether both values are equal.
        /// </summary>
        public static bool operator ==(SourceRef i1, SourceRef i2) => i1.Equals(i2);

        /// <summary>
        /// Returns whether the values are not equal.
        /// </summary>
        public static bool operator !=(SourceRef i1, SourceRef i2) => i1.Equals(i2) == false;

        /// <summary>
        /// Returns whether the source points to the given entity.
        /// </summary>
        public static bool operator ==(SourceRef source, EntityRef entity) => source.Equals(entity);

        /// <summary>
        /// Returns whether the source does not point to the given entity.
        /// </summary>
        public static bool operator !=(SourceRef source, EntityRef entity) => source.Equals(entity) == false;

        /// <summary>
        /// Returns whether the source points to the given entity.
        /// </summary>
        public static bool operator ==(EntityRef entity, SourceRef source) => source.Equals(entity);

        /// <summary>
        /// Returns whether the source does not point to the given entity.
        /// </summary>
        public static bool operator !=(EntityRef entity, SourceRef source) => source.Equals(entity) == false;

        /// <summary>
        /// Creates a reference to the entity.
        /// </summary>
        public static implicit operator SourceRef(EntityRef entity) => new SourceRef(entity);

        /// <summary>
        /// Creates a reference to the skill.
        /// </summary>
        public static implicit operator SourceRef(SkillRef skill) => new SourceRef(skill);

        /// <summary>
        /// Creates a reference to the aura.
        /// </summary>
        public static implicit operator SourceRef(AuraRef aura) => new SourceRef(aura);

        /// <summary>
        /// Creates a reference to the skill.
        /// </summary>
        public static implicit operator SourceRef(Skill skill) => new SourceRef(skill.Reference);

        /// <summary>
        /// Creates a reference to the skill.
        /// </summary>
        public static implicit operator SourceRef(Skill* skill) => new SourceRef(skill->Reference);

        /// <summary>
        /// Creates a reference to the aura.
        /// </summary>
        public static implicit operator SourceRef(Aura aura) => new SourceRef(aura.Reference);

        /// <summary>
        /// Creates a reference to the aura.
        /// </summary>
        public static implicit operator SourceRef(Aura* aura) => new SourceRef(aura->Reference);

        /// <summary>
        /// Returns <see cref="Entity"/> of the source.
        /// </summary>
        public static implicit operator EntityRef(SourceRef source) => source.Entity;

        private SourceRef GetLinkOwner(Frame frame, EntityRef entity)
        {
            SourceRef owner = GetOwner(frame);
            if (owner.IsValid == false && IsEntity)
            {
                owner = this;
            }

            if (owner.Entity == entity || owner.IsOwnedBy(frame, entity))
                return SourceRef.None;

            return owner;
        }
    }
}
