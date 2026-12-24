namespace Quantum
{
    using System;
    using System.Runtime.CompilerServices;
    using Photon.Deterministic;

    /// <summary>
    /// Reference to a target: an entity, a 2D or 3D transform, or a static collider.
    /// </summary>
    public unsafe partial struct TargetRef : IEquatable<TargetRef>
    {
        /// <summary>
        /// Default reference, not set.
        /// </summary>
        public static readonly TargetRef None = default;

        /// <summary>
        /// Type of the referenced object.
        /// </summary>
        public ETargetType Type => (ETargetType)_field_used_;

        /// <summary>
        /// True if the reference holds an object of any type.
        /// </summary>
        public bool IsSet => _field_used_ != default;

        /// <summary>
        /// True if the reference points to an entity.
        /// </summary>
        public bool IsEntity => _field_used_ == RAWTREN;

        /// <summary>
        /// True if the reference holds a 2D transform.
        /// </summary>
        public bool IsTransform2D => _field_used_ == RAWTRT2;

        /// <summary>
        /// True if the reference holds a 3D transform.
        /// </summary>
        public bool IsTransform3D => _field_used_ == RAWTRT3;

        /// <summary>
        /// True if the reference points to a static collider.
        /// </summary>
        public bool IsStaticCollider => _field_used_ == RAWTRSC;

        /// <summary>
        /// True if the held reference is valid. The referenced object may no longer exist.
        /// </summary>
        public bool IsValid
        {
            get
            {
                switch (_field_used_)
                {
                    case RAWTREN: return _RawTREN.Entity.IsValid;
                    case RAWTRSC: return _RawTRSC.Map.IsValid && _RawTRSC.ColliderIndex >= 0;
                    default:      return _field_used_ != default;
                }
            }
        }

        /// <summary>
        /// Referenced entity. Setting the value turns the reference into an entity reference.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public EntityRef Entity
        {
            get
            {
                if (_field_used_ != RAWTREN)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.Entity}, actual type: {Type}");

                return _RawTREN.Entity;
            }
            set
            {
                this            = default;
                _field_used_    = RAWTREN;
                _RawTREN.Entity = value;
            }
        }

        /// <summary>
        /// Held 2D transform. Setting the value turns the reference into a 2D transform.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public Transform2D Transform2D
        {
            get
            {
                if (_field_used_ != RAWTRT2)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.Transform2D}, actual type: {Type}");

                return new Transform2D() { Position = _RawTRT2.Position, Rotation =  _RawTRT2.Rotation };
            }
            set
            {
                this              = default;
                _field_used_      = RAWTRT2;
                _RawTRT2.Position = value.Position;
                _RawTRT2.Rotation = value.Rotation;
            }
        }

        /// <summary>
        /// Held 3D transform. Setting the value turns the reference into a 3D transform.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public Transform3D Transform3D
        {
            get
            {
                if (_field_used_ != RAWTRT3)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.Transform3D}, actual type: {Type}");

                return new Transform3D() { Position = _RawTRT3.Position, Rotation =  _RawTRT3.Rotation };
            }
            set
            {
                this              = default;
                _field_used_      = RAWTRT3;
                _RawTRT3.Position = value.Position;
                _RawTRT3.Rotation = value.Rotation;
            }
        }

        /// <summary>
        /// Held 2D position.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public FPVector2 Position2D
        {
            get
            {
                if (_field_used_ != RAWTRT2)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.Transform2D}, actual type: {Type}");

                return _RawTRT2.Position;
            }
        }

        /// <summary>
        /// Held 3D position.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public FPVector3 Position3D
        {
            get
            {
                if (_field_used_ != RAWTRT3)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.Transform3D}, actual type: {Type}");

                return _RawTRT3.Position;
            }
        }

        /// <summary>
        /// Held 2D rotation in radians.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public FP Rotation2D
        {
            get
            {
                if (_field_used_ != RAWTRT2)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.Transform2D}, actual type: {Type}");

                return _RawTRT2.Rotation;
            }
        }

        /// <summary>
        /// Held 3D rotation.
        /// </summary>
        /// <exception cref="System.InvalidCastException">The reference has a different type.</exception>
        public FPQuaternion Rotation3D
        {
            get
            {
                if (_field_used_ != RAWTRT3)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.Transform3D}, actual type: {Type}");

                return _RawTRT3.Rotation;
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
                if (_field_used_ != RAWTRSC)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.StaticCollider}, actual type: {Type}");

                return _RawTRSC.Map;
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
                if (_field_used_ != RAWTRSC)
                    throw new InvalidCastException($"Type mismatch. Requested: {ETargetType.StaticCollider}, actual type: {Type}");

                return _RawTRSC.ColliderIndex;
            }
        }

        /// <summary>
        /// Creates a reference to an entity.
        /// </summary>
        /// <param name="entity">Referenced entity.</param>
        public TargetRef(EntityRef entity)
        {
            this            = default;
            _field_used_    = RAWTREN;
            _RawTREN.Entity = entity;
        }

        /// <summary>
        /// Creates a target reference that holds a 2D transform with the given position and no rotation.
        /// </summary>
        /// <param name="position">Position of the target.</param>
        public TargetRef(FPVector2 position)
        {
            this              = default;
            _field_used_      = RAWTRT2;
            _RawTRT2.Position = position;
        }

        /// <summary>
        /// Creates a target reference that holds a 2D transform with the given position and rotation.
        /// </summary>
        /// <param name="position">Position of the target.</param>
        /// <param name="rotation">Rotation of the target in radians.</param>
        public TargetRef(FPVector2 position, FP rotation)
        {
            this              = default;
            _field_used_      = RAWTRT2;
            _RawTRT2.Position = position;
            _RawTRT2.Rotation = rotation;
        }

        /// <summary>
        /// Creates a target reference that holds a copy of the given 2D transform.
        /// </summary>
        /// <param name="transform2D">Transform to copy the values from.</param>
        public TargetRef(Transform2D transform2D)
        {
            this              = default;
            _field_used_      = RAWTRT2;
            _RawTRT2.Position = transform2D.Position;
            _RawTRT2.Rotation = transform2D.Rotation;
        }

        /// <summary>
        /// Creates a target reference that holds a 3D transform with the given position and no rotation.
        /// </summary>
        /// <param name="position">Position of the target.</param>
        public TargetRef(FPVector3 position)
        {
            this              = default;
            _field_used_      = RAWTRT3;
            _RawTRT3.Position = position;
            _RawTRT3.Rotation = FPQuaternion.Identity;
        }

        /// <summary>
        /// Creates a target reference that holds a 3D transform with the given position and rotation.
        /// </summary>
        /// <param name="position">Position of the target.</param>
        /// <param name="rotation">Rotation of the target.</param>
        public TargetRef(FPVector3 position, FPQuaternion rotation)
        {
            this              = default;
            _field_used_      = RAWTRT3;
            _RawTRT3.Position = position;
            _RawTRT3.Rotation = rotation;
        }

        /// <summary>
        /// Creates a target reference that holds a copy of the given 3D transform.
        /// </summary>
        /// <param name="transform3D">Transform to copy the values from.</param>
        public TargetRef(Transform3D transform3D)
        {
            this              = default;
            _field_used_      = RAWTRT3;
            _RawTRT3.Position = transform3D.Position;
            _RawTRT3.Rotation = transform3D.Rotation;
        }

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderData">Static collider data, for example from a physics callback. The collider belongs to the current map.</param>
        public TargetRef(Frame frame, StaticColliderData staticColliderData)
        {
            this                   = default;
            _field_used_           = RAWTRSC;
            _RawTRSC.Map           = frame.MapAssetRef.Id;
            _RawTRSC.ColliderIndex = staticColliderData.ColliderIndex;
        }

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the current map.</param>
        public TargetRef(Frame frame, int staticColliderIndex)
        {
            this                   = default;
            _field_used_           = RAWTRSC;
            _RawTRSC.Map           = frame.MapAssetRef.Id;
            _RawTRSC.ColliderIndex = staticColliderIndex;
        }

        /// <summary>
        /// Creates a reference to a static collider of the given map.
        /// </summary>
        /// <param name="map">Map asset the static collider belongs to.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the map.</param>
        public TargetRef(AssetRef map, int staticColliderIndex)
        {
            this                   = default;
            _field_used_           = RAWTRSC;
            _RawTRSC.Map           = map;
            _RawTRSC.ColliderIndex = staticColliderIndex;
        }

        /// <summary>
        /// Creates a reference to the entity or the static collider of a source.
        /// </summary>
        /// <param name="source">Source to convert.</param>
        public TargetRef(SourceRef source)
        {
            this = default;

            if (source.IsStaticCollider)
            {
                _field_used_           = RAWTRSC;
                _RawTRSC.Map           = source.StaticColliderMap;
                _RawTRSC.ColliderIndex = source.StaticColliderIndex;
            }
            else
            {
                _field_used_    = RAWTREN;
                _RawTREN.Entity = source.Entity;
            }
        }

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderData">Static collider data, for example from a physics callback. The collider belongs to the current map.</param>
        /// <returns>Reference to the static collider.</returns>
        public static TargetRef StaticCollider(Frame frame, StaticColliderData staticColliderData) => new TargetRef(frame, staticColliderData);

        /// <summary>
        /// Creates a reference to a static collider of the current map.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the current map.</param>
        /// <returns>Reference to the static collider.</returns>
        public static TargetRef StaticCollider(Frame frame, int staticColliderIndex) => new TargetRef(frame, staticColliderIndex);

        /// <summary>
        /// Creates a reference to a static collider of the given map.
        /// </summary>
        /// <param name="map">Map asset the static collider belongs to.</param>
        /// <param name="staticColliderIndex">Index of the static collider in the map.</param>
        /// <returns>Reference to the static collider.</returns>
        public static TargetRef StaticCollider(AssetRef map, int staticColliderIndex) => new TargetRef(map, staticColliderIndex);

        /// <summary>
        /// Gets a target reference that holds the current transform of the target. The target itself is not modified.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="transformTarget">Target reference that holds the current transform of the target.</param>
        /// <returns>True if the target has a transform.</returns>
        public bool ResolveTransform(Frame frame, out TargetRef transformTarget)
        {
            transformTarget = this;

            if (transformTarget.ResolveTransform(frame))
                return true;

            transformTarget = default;
            return false;
        }

        /// <summary>
        /// Replaces the reference with the current transform of the referenced entity or static collider.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>True if the reference holds a transform now. False if the target has no transform, the reference is not modified then.</returns>
        public bool ResolveTransform(Frame frame)
        {
            if (_field_used_ == RAWTRT3 || _field_used_ == RAWTRT2)
                return true;

            if (_field_used_ == RAWTREN)
            {
                if (frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform3D* transform3D))
                {
                    Transform3D = *transform3D;
                    return true;
                }

                if (frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform2D* transform2D))
                {
                    Transform2D = *transform2D;
                    return true;
                }
            }
            else if (_field_used_ == RAWTRSC)
            {
                if (TryGetStaticCollider3D(frame, out MapStaticCollider3D staticCollider3D))
                {
                    Transform3D = new Transform3D() { Position = staticCollider3D.Position, Rotation = staticCollider3D.Rotation };
                    return true;
                }

                if (TryGetStaticCollider2D(frame, out MapStaticCollider2D staticCollider2D))
                {
                    Transform2D = new Transform2D() { Position = staticCollider2D.Position, Rotation = staticCollider2D.Rotation };
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the current position of the target, or a zero vector if the reference is not set or the target has no transform. A 2D position is converted to 3D.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <returns>Position of the target in 3D.</returns>
        public FPVector3 ResolvePosition(Frame frame)
        {
            if (_field_used_ == default)
                return default;

            if (_field_used_ == RAWTREN)
            {
                if (frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform3D* transform3D))
                {
                    return transform3D->Position;
                }

                if (frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform2D* transform2D))
                {
#if QUANTUM_XY
                    return transform2D->Position.XYO;
#else
                    return transform2D->Position.XOY;
#endif
                }
            }
            else if (_field_used_ == RAWTRT2)
            {
#if QUANTUM_XY
                return _RawTRT2.Position.XYO;
#else
                return _RawTRT2.Position.XOY;
#endif
            }
            else if (_field_used_ == RAWTRT3)
            {
                return _RawTRT3.Position;
            }
            else if (_field_used_ == RAWTRSC)
            {
                if (TryGetStaticCollider3D(frame, out MapStaticCollider3D staticCollider3D))
                {
                    return staticCollider3D.Position;
                }

                if (TryGetStaticCollider2D(frame, out MapStaticCollider2D staticCollider2D))
                {
#if QUANTUM_XY
                    return staticCollider2D.Position.XYO;
#else
                    return staticCollider2D.Position.XOY;
#endif
                }
            }
            else
            {
                throw new NotImplementedException($"{Type}");
            }

            return default;
        }

        /// <summary>
        /// Sets the position and rotation of an entity to those of the target by writing its transform directly. The target and the entity must be in the same dimension, 2D or 3D.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity to move.</param>
        /// <param name="setPosition">Applies the position of the target.</param>
        /// <param name="setRotation">Applies the rotation of the target.</param>
        /// <returns>True if the position or the rotation of the entity was set, false if the entity is in a different dimension than the target.</returns>
        public bool Move(Frame frame, EntityRef entity, bool setPosition = true, bool setRotation = true)
        {
            if (_field_used_ == default)
                return false;

            bool result = false;

            if (_field_used_ == RAWTREN)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform2D* target2D) && frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform2D* source2D))
                {
                    if (setPosition) { target2D->Position = source2D->Position; result = true; }
                    if (setRotation) { target2D->Rotation = source2D->Rotation; result = true; }
                }

                if (frame.Unsafe.TryGetPointer(entity, out Transform3D* target3D) && frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform3D* source3D))
                {
                    if (setPosition) { target3D->Position = source3D->Position; result = true; }
                    if (setRotation) { target3D->Rotation = source3D->Rotation; result = true; }
                }
            }
            else if (_field_used_ == RAWTRT2)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform2D* target2D))
                {
                    if (setPosition) { target2D->Position = _RawTRT2.Position; result = true; }
                    if (setRotation) { target2D->Rotation = _RawTRT2.Rotation; result = true; }
                }
            }
            else if (_field_used_ == RAWTRT3)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform3D* target3D))
                {
                    if (setPosition) { target3D->Position = _RawTRT3.Position; result = true; }
                    if (setRotation) { target3D->Rotation = _RawTRT3.Rotation; result = true; }
                }
            }
            else if (_field_used_ == RAWTRSC)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform3D* target3D) && TryGetStaticCollider3D(frame, out MapStaticCollider3D staticCollider3D))
                {
                    if (setPosition) { target3D->Position = staticCollider3D.Position; result = true; }
                    if (setRotation) { target3D->Rotation = staticCollider3D.Rotation; result = true; }
                }

                if (frame.Unsafe.TryGetPointer(entity, out Transform2D* target2D) && TryGetStaticCollider2D(frame, out MapStaticCollider2D staticCollider2D))
                {
                    if (setPosition) { target2D->Position = staticCollider2D.Position; result = true; }
                    if (setRotation) { target2D->Rotation = staticCollider2D.Rotation; result = true; }
                }
            }
            else
            {
                throw new NotImplementedException($"{Type}");
            }

            return result;
        }

        /// <summary>
        /// Teleports an entity to the position and rotation of the target. The view does not interpolate a teleport. The target and the entity must be in the same dimension, 2D or 3D.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="entity">Entity to move.</param>
        /// <param name="setPosition">Applies the position of the target.</param>
        /// <param name="setRotation">Applies the rotation of the target.</param>
        /// <returns>True if the position or the rotation of the entity was set, false if the entity is in a different dimension than the target.</returns>
        public bool Teleport(Frame frame, EntityRef entity, bool setPosition = true, bool setRotation = true)
        {
            if (_field_used_ == default)
                return false;

            bool result = false;

            if (_field_used_ == RAWTREN)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform2D* target2D) && frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform2D* source2D))
                {
                    if (setPosition) { target2D->Teleport(frame, source2D->Position); result = true; }
                    if (setRotation) { target2D->Teleport(frame, source2D->Rotation); result = true; }
                }

                if (frame.Unsafe.TryGetPointer(entity, out Transform3D* target3D) && frame.Unsafe.TryGetPointer(_RawTREN.Entity, out Transform3D* source3D))
                {
                    if (setPosition) { target3D->Teleport(frame, source3D->Position); result = true; }
                    if (setRotation) { target3D->Teleport(frame, source3D->Rotation); result = true; }
                }
            }
            else if (_field_used_ == RAWTRT2)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform2D* target2D))
                {
                    if (setPosition) { target2D->Teleport(frame, _RawTRT2.Position); result = true; }
                    if (setRotation) { target2D->Teleport(frame, _RawTRT2.Rotation); result = true; }
                }
            }
            else if (_field_used_ == RAWTRT3)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform3D* target3D))
                {
                    if (setPosition) { target3D->Teleport(frame, _RawTRT3.Position); result = true; }
                    if (setRotation) { target3D->Teleport(frame, _RawTRT3.Rotation); result = true; }
                }
            }
            else if (_field_used_ == RAWTRSC)
            {
                if (frame.Unsafe.TryGetPointer(entity, out Transform3D* target3D) && TryGetStaticCollider3D(frame, out MapStaticCollider3D staticCollider3D))
                {
                    if (setPosition) { target3D->Teleport(frame, staticCollider3D.Position); result = true; }
                    if (setRotation) { target3D->Teleport(frame, staticCollider3D.Rotation); result = true; }
                }

                if (frame.Unsafe.TryGetPointer(entity, out Transform2D* target2D) && TryGetStaticCollider2D(frame, out MapStaticCollider2D staticCollider2D))
                {
                    if (setPosition) { target2D->Teleport(frame, staticCollider2D.Position); result = true; }
                    if (setRotation) { target2D->Teleport(frame, staticCollider2D.Rotation); result = true; }
                }
            }
            else
            {
                throw new NotImplementedException($"{Type}");
            }

            return result;
        }

        /// <summary>
        /// Returns whether both references hold the same object or the same transform.
        /// </summary>
        /// <param name="other">Reference to compare with.</param>
        /// <returns>True if both references hold the same object or the same transform.</returns>
        public bool Equals(TargetRef other)
        {
            if (_field_used_ != other._field_used_)
                return false;

            switch (_field_used_)
            {
                case RAWTREN: return _RawTREN.Entity == other._RawTREN.Entity;
                case RAWTRT2: return Equals(_RawTRT2.Position, other._RawTRT2.Position) && Equals(_RawTRT2.Rotation, other._RawTRT2.Rotation);
                case RAWTRT3: return Equals(_RawTRT3.Position, other._RawTRT3.Position) && Equals(_RawTRT3.Rotation, other._RawTRT3.Rotation);
                case RAWTRSC: return _RawTRSC.Map == other._RawTRSC.Map && _RawTRSC.ColliderIndex == other._RawTRSC.ColliderIndex;
                default:      return true;
            }
        }

        /// <summary>
        /// Returns whether the reference points to the given entity.
        /// </summary>
        /// <param name="entity">Entity to compare with.</param>
        /// <returns>True if the reference points to the given entity.</returns>
        public bool Equals(EntityRef entity)
        {
            return IsEntity && _RawTREN.Entity == entity;
        }

        /// <summary>
        /// Returns whether the reference points to the entity or the static collider of the given source.
        /// </summary>
        /// <param name="source">Source to compare with.</param>
        /// <returns>True if the reference points to the entity or the static collider of the given source.</returns>
        public bool Equals(SourceRef source)
        {
            if (source.IsStaticCollider)
                return IsStaticCollider && _RawTRSC.Map == source.StaticColliderMap && _RawTRSC.ColliderIndex == source.StaticColliderIndex;

            return Equals(source.Entity);
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is TargetRef other && Equals(other);
        }

        /// <summary>
        /// Returns whether both values are equal.
        /// </summary>
        public static bool operator ==(TargetRef t1, TargetRef t2) => t1.Equals(t2);

        /// <summary>
        /// Returns whether the values are not equal.
        /// </summary>
        public static bool operator !=(TargetRef t1, TargetRef t2) => t1.Equals(t2) == false;

        /// <summary>
        /// Returns whether both values are equal.
        /// </summary>
        public static bool operator ==(TargetRef target, EntityRef entity) => target.Equals(entity);

        /// <summary>
        /// Returns whether the values are not equal.
        /// </summary>
        public static bool operator !=(TargetRef target, EntityRef entity) => target.Equals(entity) == false;

        /// <summary>
        /// Returns whether both values are equal.
        /// </summary>
        public static bool operator ==(EntityRef entity, TargetRef target) => target.Equals(entity);

        /// <summary>
        /// Returns whether the values are not equal.
        /// </summary>
        public static bool operator !=(EntityRef entity, TargetRef target) => target.Equals(entity) == false;

        /// <summary>
        /// Returns whether the reference points to the entity or the static collider of the source.
        /// </summary>
        public static bool operator ==(TargetRef target, SourceRef source) => target.Equals(source);

        /// <summary>
        /// Returns whether the reference does not point to the entity or the static collider of the source.
        /// </summary>
        public static bool operator !=(TargetRef target, SourceRef source) => target.Equals(source) == false;

        /// <summary>
        /// Returns whether the reference points to the entity or the static collider of the source.
        /// </summary>
        public static bool operator ==(SourceRef source, TargetRef target) => target.Equals(source);

        /// <summary>
        /// Returns whether the reference does not point to the entity or the static collider of the source.
        /// </summary>
        public static bool operator !=(SourceRef source, TargetRef target) => target.Equals(source) == false;

        /// <summary>
        /// Creates a reference to the entity or the static collider of the source.
        /// </summary>
        public static implicit operator TargetRef(SourceRef source) => new TargetRef(source);

        /// <summary>
        /// Creates a reference to the entity.
        /// </summary>
        public static implicit operator TargetRef(EntityRef entity) => new TargetRef(entity);

        /// <summary>
        /// Creates a target reference that holds a 2D transform with the position and no rotation.
        /// </summary>
        public static implicit operator TargetRef(FPVector2 position2D) => new TargetRef(position2D);

        /// <summary>
        /// Creates a target reference that holds a 3D transform with the position and no rotation.
        /// </summary>
        public static implicit operator TargetRef(FPVector3 position3D) => new TargetRef(position3D);

        /// <summary>
        /// Creates a target reference that holds a copy of the 2D transform.
        /// </summary>
        public static implicit operator TargetRef(Transform2D transform2D) => new TargetRef(transform2D);

        /// <summary>
        /// Creates a target reference that holds a copy of the 3D transform.
        /// </summary>
        public static implicit operator TargetRef(Transform3D transform3D) => new TargetRef(transform3D);

        /// <summary>
        /// Returns the referenced entity, or <see cref="EntityRef.None"/> if the reference does not point to an entity.
        /// </summary>
        public static implicit operator EntityRef(TargetRef targetRef) => targetRef.IsEntity ? targetRef._RawTREN.Entity : EntityRef.None;

        private bool TryGetStaticCollider2D(Frame frame, out MapStaticCollider2D collider)
        {
            if (TryGetStaticColliderMap(frame, out Map map))
            {
                MapStaticCollider2D[] colliders = map.StaticColliders2D;
                if (colliders != null && _RawTRSC.ColliderIndex < colliders.Length)
                {
                    collider = colliders[_RawTRSC.ColliderIndex];
                    return true;
                }
            }

            collider = default;
            return false;
        }

        private bool TryGetStaticCollider3D(Frame frame, out MapStaticCollider3D collider)
        {
            if (TryGetStaticColliderMap(frame, out Map map))
            {
                MapStaticCollider3D[] colliders = map.StaticColliders3D;
                if (colliders != null && _RawTRSC.ColliderIndex < colliders.Length)
                {
                    collider = colliders[_RawTRSC.ColliderIndex];
                    return true;
                }
            }

            collider = default;
            return false;
        }

        private bool TryGetStaticColliderMap(Frame frame, out Map map)
        {
            if (_RawTRSC.ColliderIndex >= 0 && _RawTRSC.Map.IsValid)
            {
                map = _RawTRSC.Map == frame.MapAssetRef.Id ? frame.Map : frame.FindAsset<Map>(_RawTRSC.Map.Id);
                return map != null;
            }

            map = null;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool Equals(FP value, FP other) => value.RawValue == other.RawValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool Equals(FPVector2 value, FPVector2 other) => value.X.RawValue == other.X.RawValue && value.Y.RawValue == other.Y.RawValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool Equals(FPVector3 value, FPVector3 other) => value.X.RawValue == other.X.RawValue && value.Y.RawValue == other.Y.RawValue && value.Z.RawValue == other.Z.RawValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool Equals(FPQuaternion value, FPQuaternion other) => value.X.RawValue == other.X.RawValue && value.Y.RawValue == other.Y.RawValue && value.Z.RawValue == other.Z.RawValue && value.W.RawValue == other.W.RawValue;
    }
}
