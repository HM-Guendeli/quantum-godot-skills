namespace Quantum.Addons.Skills
{
    using System.Collections.Generic;
    using Godot;
    using Photon.Deterministic;
    using Quantum;
    using Quantum.Collections;

    /// <summary>
    /// Node of an entity view scene, next to its <see cref="QuantumEntityView"/>, that spawns view objects for the auras of its entity. The scenes are assigned in <see cref="AuraConfig.ViewObjects"/>.
    /// A scene is spawned when the aura raises the event selected in <see cref="AuraViewObject.SpawnEvent"/>.
    /// A scene spawned on the <c>Added</c> event with <see cref="AuraViewObject.AutoDespawn"/> is despawned once a verified frame confirms that the aura was removed from Quantum simulation.
    /// Other objects are not tracked after their event is confirmed.
    /// Objects are spawned from <see cref="Pool"/> if it is set, otherwise they are instantiated and destroyed.
    /// Scripts that react to aura events subscribe to <see cref="AuraAdded"/>, <see cref="AuraRemoved"/> and <see cref="AuraRefreshed"/>, which pass the phase of each event.
    /// </summary>
    /// <remarks>
    /// Quantum Godot: a port of the Unity component of the same name on <see cref="IEntityViewListener"/>. "Prefab" in the code is the config's <see cref="AuraViewObject"/> entry
    /// (the spawn settings and the scene), the spawned instance is a <see cref="AuraViewObjectNode"/>. Main thread, inside <c>Service()</c>.
    /// </remarks>
    [GlobalClass]
    public unsafe sealed partial class AurasView : Node, IEntityViewListener
    {
        /// <summary>
        /// Pool the view objects are spawned from and returned to. If not set, objects are instantiated and destroyed.
        /// Set it before the game starts. A despawned object is returned to the current pool once its <see cref="AuraViewObject.DestroyDelay"/> has passed.
        /// </summary>
        public static IViewObjectPool<AuraViewObjectNode> Pool;

        /// <summary>
        /// Raised for every <c>Added</c> event of an aura of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event AuraAddedHandler AuraAdded;

        /// <summary>
        /// Raised for every <c>Removed</c> event of an aura of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event AuraRemovedHandler AuraRemoved;

        /// <summary>
        /// Raised for every <c>Refreshed</c> event of an aura of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event AuraRefreshedHandler AuraRefreshed;

        /// <summary>
        /// Node the objects are spawned at and, with <see cref="AuraViewObject.AttachToOwner"/>, parented to. If not set, the <see cref="QuantumEntityView.Target"/> of the entity view.
        /// </summary>
        [Export] public Node3D SpawnRoot;

        /// <summary>
        /// Entity view this node belongs to, null while it is not active.
        /// </summary>
        public QuantumEntityView EntityView => _view;

        /// <summary>
        /// Quantum game of the entity view, null while it is not active.
        /// </summary>
        public QuantumGame Game => _view?.Game;

        /// <summary>
        /// Entity of the entity view, <see cref="EntityRef.None"/> while it is not active.
        /// </summary>
        public EntityRef EntityRef => _view != null ? _view.EntityRef : EntityRef.None;

        /// <summary>
        /// True between the activation and the deactivation of the entity view.
        /// </summary>
        public bool IsActive => _view != null;

        private Frame PredictedFrame => _view?.PredictedFrame;
        private Frame VerifiedFrame  => _view?.VerifiedFrame;

        private QuantumEntityView     _view;
        private Node3D                _root;
        private DispatchableFilter    _gameFilter;
        private double                _time;
        private List<PendingEvent>    _pendingEvents    = new List<PendingEvent>();
        private List<ActiveObject>    _activeObjects    = new List<ActiveObject>();
        private List<PredictedObject> _predictedObjects = new List<PredictedObject>();
        private List<DespawnedObject> _destroyQueue     = new List<DespawnedObject>();
        private int                   _resyncFrame;

        /// <summary>
        /// Synchronizes the objects of active auras with the verified frame. Objects of auras that no longer exist are despawned and missing objects are spawned.
        /// Only scenes spawned on the <c>Added</c> event with <see cref="AuraViewObject.AutoDespawn"/> are affected.
        /// Called automatically when the view is activated and when the game is resynchronized or changed.
        /// After an activation or a game change it is called once more when the verified frame reaches the predicted frame of that moment, because earlier events are not tracked.
        /// </summary>
        /// <remarks>
        /// Objects that wait for the confirmation of their predicted event are kept.
        /// The method changes nothing if the objects already match the frame, so it is safe to call it repeatedly.
        /// </remarks>
        /// <param name="scheduleResync">If true, the method is called once more when the verified frame reaches the current predicted frame.</param>
        public void Synchronize(bool scheduleResync = false)
        {
            if (scheduleResync)
            {
                Frame predictedFrame = PredictedFrame;
                _resyncFrame = predictedFrame != null ? predictedFrame.Number : 0;
            }

            Frame frame = VerifiedFrame;
            if (frame == null)
                return;

            bool hasAuras = frame.Unsafe.TryGetPointer(EntityRef, out Auras* auras);

            for (int i = _activeObjects.Count - 1; i >= 0; --i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.IsConfirmed == false)
                    continue;
                if (hasAuras && auras->HasAura(frame, activeObject.AuraRef))
                    continue;

                _activeObjects.RemoveAt(i);

                DeinitializeViewObject(activeObject.ViewObject, EDespawnReason.Deactivated);
            }

            if (hasAuras == false)
                return;

            QList<Aura> activeAuras = frame.ResolveList(auras->Active);
            for (int i = 0, count = activeAuras.Count; i < count; ++i)
            {
                Aura* aura = activeAuras.GetPointer(i);
                if (aura->IsDestroyed)
                    continue;

                AuraConfig auraConfig = frame.FindAsset<AuraConfig>(aura->Config);
                if (auraConfig != null)
                {
                    SpawnActiveObjects(default, aura->Reference, auraConfig, true);
                }
            }
        }

        /// <inheritdoc/>
        public void OnActivate(QuantumEntityView view, Frame frame)
        {
            _view = view;
            _root = SpawnRoot ?? (view.Target == null || view.Target.IsEmpty ? null : view.GetNodeOrNull<Node3D>(view.Target));

            if (_root == null)
            {
                Log.Error($"{nameof(AurasView)} {GetPath()}: the {nameof(QuantumEntityView.Target)} of the entity view is not a {nameof(Node3D)} and {nameof(SpawnRoot)} is not set, no view objects are spawned.");
            }

            _gameFilter ??= game => game == Game;

            // The simulation can run while the tree is paused. A missed event or confirmation would leave its objects behind, so the handlers are always called.
            QuantumCallback.Subscribe<CallbackGameResynced>(this, OnGameResynced, _gameFilter, onlyWhileProcessing: false);
            QuantumCallback.Subscribe<CallbackEventCanceled>(this, OnEventCanceled, _gameFilter, onlyWhileProcessing: false);
            QuantumCallback.Subscribe<CallbackEventConfirmed>(this, OnEventConfirmed, _gameFilter, onlyWhileProcessing: false);

            QuantumEvent.Subscribe<EventAuraAdded>(this, OnAuraAdded, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventAuraRemoved>(this, OnAuraRemoved, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventAuraRefreshed>(this, OnAuraRefreshed, _gameFilter, onlyWhileProcessing: false);

            Synchronize(true);
        }

        /// <inheritdoc/>
        public void OnDeactivate(QuantumEntityView view)
        {
            QuantumCallback.UnsubscribeListener(this);
            QuantumEvent.UnsubscribeListener(this);

            ClearObjects();

            _view = null;
            _root = null;
        }

        /// <inheritdoc/>
        public void OnUpdateView(QuantumEntityView view)
        {
            if (_resyncFrame > 0)
            {
                Frame frame = VerifiedFrame;
                if (frame != null && frame.Number >= _resyncFrame)
                {
                    _resyncFrame = 0;

                    Synchronize(false);
                }
            }

            _time += GetProcessDeltaTime();

            for (int i = _destroyQueue.Count - 1; i >= 0; --i)
            {
                DespawnedObject despawnedObject = _destroyQueue[i];
                if (despawnedObject.DestroyTime > _time)
                    continue;

                int lastIndex = _destroyQueue.Count - 1;
                _destroyQueue[i] = _destroyQueue[lastIndex];
                _destroyQueue.RemoveAt(lastIndex);

                DestroyViewObject(despawnedObject.ViewObject);
            }
        }

        /// <inheritdoc/>
        public void OnGameChanged(QuantumEntityView view)
        {
            ClearObjects();
            Synchronize(true);
        }

        private void OnGameResynced(CallbackGameResynced callback)
        {
            Synchronize();
        }

        private void OnEventCanceled(CallbackEventCanceled callback)
        {
            CancelAuraEvent(callback.EventKey);
        }

        private void OnEventConfirmed(CallbackEventConfirmed callback)
        {
            ConfirmAuraEvent(callback.EventKey);
        }

        private void OnAuraAdded(EventAuraAdded auraEvent)
        {
            if (auraEvent.Aura.Owner != EntityRef)
                return;

            ProcessAuraEvent(auraEvent, EAuraEvent.Added, auraEvent.Instigator, 0, default);
        }

        private void OnAuraRemoved(EventAuraRemoved auraEvent)
        {
            if (auraEvent.Aura.Owner != EntityRef)
                return;

            ProcessAuraEvent(auraEvent, EAuraEvent.Removed, default, 0, default);
        }

        private void OnAuraRefreshed(EventAuraRefreshed auraEvent)
        {
            if (auraEvent.Aura.Owner != EntityRef)
                return;

            ProcessAuraEvent(auraEvent, EAuraEvent.Refreshed, auraEvent.Instigator, auraEvent.Stacks, auraEvent.Duration);
        }

        private void ProcessAuraEvent(EventAuraEvent auraEvent, EAuraEvent eventType, SourceRef instigator, byte stacks, FP duration)
        {
            if (IsActive == false)
                return;

            AuraConfig auraConfig = auraEvent.Config;

            PendingEvent pendingEvent = new PendingEvent()
            {
                EventKey   = auraEvent,
                EventType  = eventType,
                AuraRef    = auraEvent.Aura,
                AuraConfig = auraConfig,
                Instigator = instigator,
                Stacks     = stacks,
                Duration   = duration
            };

            _pendingEvents.Add(pendingEvent);

            if (HasViewObjects(auraConfig))
            {
                if (eventType == EAuraEvent.Added)
                {
                    SpawnActiveObjects(auraEvent, auraEvent.Aura, auraConfig, false);
                }

                SpawnEventObjects(auraEvent, eventType, auraEvent.Aura, auraConfig, ESpawnFrame.Predicted);
            }

            RaiseAuraEvent(pendingEvent, EEventPhase.Predicted);

            if (auraEvent.Synced)
            {
                ConfirmAuraEvent(auraEvent);
            }
        }

        private void ConfirmAuraEvent(EventKey eventKey)
        {
            if (RemovePendingEvent(eventKey, out PendingEvent pendingEvent) == false)
                return;

            for (int i = _predictedObjects.Count - 1; i >= 0; --i)
            {
                if (_predictedObjects[i].EventKey.Equals(eventKey))
                {
                    _predictedObjects.RemoveAt(i);
                }
            }

            if (HasViewObjects(pendingEvent.AuraConfig))
            {
                SpawnEventObjects(pendingEvent.EventKey, pendingEvent.EventType, pendingEvent.AuraRef, pendingEvent.AuraConfig, ESpawnFrame.Verified);

                bool hasAura = HasAura(VerifiedFrame, pendingEvent.AuraRef);

                if (hasAura || pendingEvent.EventType == EAuraEvent.Added)
                {
                    SpawnActiveObjects(pendingEvent.EventKey, pendingEvent.AuraRef, pendingEvent.AuraConfig, true);
                }

                if (hasAura == false)
                {
                    RemoveActiveObjects(pendingEvent.EventKey, pendingEvent.AuraRef);
                }
            }

            RaiseAuraEvent(pendingEvent, EEventPhase.Verified);
        }

        private void CancelAuraEvent(EventKey eventKey)
        {
            if (RemovePendingEvent(eventKey, out PendingEvent pendingEvent) == false)
                return;

            for (int i = _predictedObjects.Count - 1; i >= 0; --i)
            {
                PredictedObject predictedObject = _predictedObjects[i];
                if (predictedObject.EventKey.Equals(eventKey))
                {
                    _predictedObjects.RemoveAt(i);

                    DeinitializeViewObject(predictedObject.ViewObject, EDespawnReason.Mispredicted);
                }
            }

            for (int i = _activeObjects.Count - 1; i >= 0; --i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.IsConfirmed == false && activeObject.EventKey.Equals(eventKey))
                {
                    _activeObjects.RemoveAt(i);

                    DeinitializeViewObject(activeObject.ViewObject, EDespawnReason.Mispredicted);
                }
            }

            RaiseAuraEvent(pendingEvent, EEventPhase.Canceled);
        }

        private void RaiseAuraEvent(PendingEvent pendingEvent, EEventPhase eventPhase)
        {
            try
            {
                switch (pendingEvent.EventType)
                {
                    case EAuraEvent.Added:
                        if (AuraAdded != null)
                        {
                            AuraAdded.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.AuraRef, pendingEvent.AuraConfig, pendingEvent.Instigator);
                        }
                        break;
                    case EAuraEvent.Removed:
                        if (AuraRemoved != null)
                        {
                            AuraRemoved.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.AuraRef, pendingEvent.AuraConfig);
                        }
                        break;
                    case EAuraEvent.Refreshed:
                        if (AuraRefreshed != null)
                        {
                            AuraRefreshed.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.AuraRef, pendingEvent.AuraConfig, pendingEvent.Instigator, pendingEvent.Stacks, pendingEvent.Duration);
                        }
                        break;
                }
            }
            catch (System.Exception exception)
            {
                Log.Exception(exception);
            }
        }

        private void SpawnActiveObjects(EventKey eventKey, AuraRef auraRef, AuraConfig auraConfig, bool isConfirmed)
        {
            for (int i = 0, count = auraConfig.ViewObjects.Length; i < count; ++i)
            {
                AuraViewObject prefab = auraConfig.ViewObjects[i];
                if (prefab == null)
                    continue;
                if (prefab.AutoDespawn == false || prefab.SupportsAutoDespawn == false)
                    continue;
                if (isConfirmed == false && prefab.SpawnFrame == ESpawnFrame.Verified)
                    continue;

                int index = FindActiveObjectIndex(auraRef, prefab);
                if (index >= 0)
                {
                    ActiveObject existingObject = _activeObjects[index];
                    if (isConfirmed)
                    {
                        existingObject.IsConfirmed = true;
                        _activeObjects[index] = existingObject;
                    }
                    else if (existingObject.IsConfirmed == false)
                    {
                        existingObject.EventKey = eventKey;
                        _activeObjects[index] = existingObject;
                    }

                    continue;
                }

                ActiveObject activeObject = new ActiveObject()
                {
                    EventKey    = eventKey,
                    AuraRef     = auraRef,
                    Prefab      = prefab,
                    ViewObject  = InitializeViewObject(auraRef, auraConfig, prefab),
                    IsConfirmed = isConfirmed
                };

                _activeObjects.Add(activeObject);
            }
        }

        private void RemoveActiveObjects(EventKey eventKey, AuraRef auraRef)
        {
            for (int i = _activeObjects.Count - 1; i >= 0; --i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.AuraRef != auraRef)
                    continue;
                if (activeObject.IsConfirmed == false && activeObject.EventKey.Equals(eventKey) == false)
                    continue;

                _activeObjects.RemoveAt(i);

                DeinitializeViewObject(activeObject.ViewObject, EDespawnReason.Deactivated);
            }
        }

        private void SpawnEventObjects(EventKey eventKey, EAuraEvent eventType, AuraRef auraRef, AuraConfig auraConfig, ESpawnFrame spawnFrame)
        {
            for (int i = 0, count = auraConfig.ViewObjects.Length; i < count; ++i)
            {
                AuraViewObject prefab = auraConfig.ViewObjects[i];
                if (prefab == null)
                    continue;
                if (prefab.SpawnEvent != eventType || prefab.SpawnFrame != spawnFrame)
                    continue;
                if (prefab.AutoDespawn && prefab.SupportsAutoDespawn)
                    continue;

                AuraViewObjectNode viewObject = InitializeViewObject(auraRef, auraConfig, prefab);

                if (spawnFrame == ESpawnFrame.Predicted)
                {
                    PredictedObject predictedObject = new PredictedObject()
                    {
                        EventKey   = eventKey,
                        ViewObject = viewObject
                    };

                    _predictedObjects.Add(predictedObject);
                }
            }
        }

        private void ClearObjects()
        {
            for (int i = _activeObjects.Count - 1; i >= 0; --i)
            {
                DeinitializeViewObject(_activeObjects[i].ViewObject, EDespawnReason.Removed);
            }

            for (int i = 0, count = _destroyQueue.Count; i < count; ++i)
            {
                DestroyViewObject(_destroyQueue[i].ViewObject);
            }

            _pendingEvents.Clear();
            _activeObjects.Clear();
            _predictedObjects.Clear();
            _destroyQueue.Clear();

            _resyncFrame = 0;
        }

        private bool RemovePendingEvent(EventKey eventKey, out PendingEvent pendingEvent)
        {
            for (int i = 0, count = _pendingEvents.Count; i < count; ++i)
            {
                if (_pendingEvents[i].EventKey.Equals(eventKey))
                {
                    pendingEvent = _pendingEvents[i];
                    _pendingEvents.RemoveAt(i);

                    return true;
                }
            }

            pendingEvent = default;
            return false;
        }

        private int FindActiveObjectIndex(AuraRef auraRef, AuraViewObject prefab)
        {
            for (int i = 0, count = _activeObjects.Count; i < count; ++i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.AuraRef == auraRef && activeObject.Prefab == prefab)
                    return i;
            }

            return -1;
        }

        private bool HasAura(Frame frame, AuraRef auraRef)
        {
            if (frame == null)
                return false;
            if (frame.Unsafe.TryGetPointer(EntityRef, out Auras* auras) == false)
                return false;

            return auras->HasAura(frame, auraRef);
        }

        private AuraViewObjectNode InitializeViewObject(AuraRef auraRef, AuraConfig auraConfig, AuraViewObject prefab)
        {
            if (_root == null)
                return null;

            PackedScene scene = ViewObjectScenes.Get(prefab.Scene, auraConfig);
            if (scene == null)
                return null;

            // An unattached object is a child of the manager, a plain node, so its transform is in world space and it does not outlive the level.
            Node                parent    = prefab.AttachToOwner ? _root : _view.Manager;
            Godot.Transform3D   transform = prefab.AttachToOwner ? Godot.Transform3D.Identity : _root.GlobalTransform.Orthonormalized();
            AuraViewObjectNode viewObject = Pool != null ? Pool.Get(scene, transform, parent) : ViewObjectScenes.Instantiate<AuraViewObjectNode>(scene, transform, parent);
            if (viewObject == null)
                return null;

            viewObject.Released = OnViewObjectReleased;
            viewObject.Initialize(Game, auraRef, auraConfig, prefab);

            return viewObject.IsSpawned ? viewObject : null;
        }

        private void DeinitializeViewObject(AuraViewObjectNode viewObject, EDespawnReason reason)
        {
            if (IsInstanceValid(viewObject) == false || viewObject.IsSpawned == false)
                return;

            float delay = 0.0f;

            if (reason == EDespawnReason.Deactivated)
            {
                delay = viewObject.Entry.DestroyDelay;
            }
            else if (reason == EDespawnReason.Mispredicted && viewObject.Entry.SupportsCancelTime)
            {
                delay = viewObject.Entry.CancelTime;
            }

            viewObject.Deinitialize(reason, delay);

            if (delay <= 0.0f)
            {
                DestroyViewObject(viewObject);
                return;
            }

            DespawnedObject despawnedObject = new DespawnedObject()
            {
                ViewObject  = viewObject,
                DestroyTime = _time + delay
            };

            _destroyQueue.Add(despawnedObject);
        }

        private void OnViewObjectReleased(AuraViewObjectNode viewObject)
        {
            // The pool can give the object to another aura, so nothing here may refer to it. An active entry stays, or the object would spawn again.
            for (int i = 0, count = _activeObjects.Count; i < count; ++i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.ViewObject == viewObject)
                {
                    activeObject.ViewObject = null;
                    _activeObjects[i] = activeObject;
                }
            }

            _predictedObjects.RemoveAll(predictedObject => predictedObject.ViewObject == viewObject);

            DestroyViewObject(viewObject);
        }

        private void DestroyViewObject(AuraViewObjectNode viewObject)
        {
            if (IsInstanceValid(viewObject) == false || viewObject.IsSpawned || viewObject.IsQueuedForDeletion())
                return;

            if (Pool != null)
            {
                viewObject.GetParent()?.RemoveChild(viewObject);

                Pool.Return(viewObject);
            }
            else
            {
                viewObject.QueueFree();
            }
        }

        private static bool HasViewObjects(AuraConfig auraConfig)
        {
            return ReferenceEquals(auraConfig, null) == false && auraConfig.ViewObjects.Length > 0;
        }

        /// <summary>
        /// Handles the <see cref="AuraAdded"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="auraRef">Reference of the aura.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="instigator">Source that added the aura.</param>
        public delegate void AuraAddedHandler(EventKey eventKey, EEventPhase eventPhase, AuraRef auraRef, AuraConfig auraConfig, SourceRef instigator);

        /// <summary>
        /// Handles the <see cref="AuraRemoved"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="auraRef">Reference of the aura.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        public delegate void AuraRemovedHandler(EventKey eventKey, EEventPhase eventPhase, AuraRef auraRef, AuraConfig auraConfig);

        /// <summary>
        /// Handles the <see cref="AuraRefreshed"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="auraRef">Reference of the aura.</param>
        /// <param name="auraConfig">Config of the aura.</param>
        /// <param name="instigator">Source that refreshed the aura.</param>
        /// <param name="stacks">Stacks of the aura after the refresh.</param>
        /// <param name="duration">Duration of the aura after the refresh.</param>
        public delegate void AuraRefreshedHandler(EventKey eventKey, EEventPhase eventPhase, AuraRef auraRef, AuraConfig auraConfig, SourceRef instigator, byte stacks, FP duration);

        private struct PendingEvent
        {
            public EventKey   EventKey;
            public EAuraEvent EventType;
            public AuraRef    AuraRef;
            public AuraConfig AuraConfig;
            public SourceRef  Instigator;
            public byte       Stacks;
            public FP         Duration;
        }

        private struct ActiveObject
        {
            public EventKey       EventKey;
            public AuraRef        AuraRef;
            public AuraViewObject Prefab;
            public AuraViewObjectNode ViewObject;
            public bool           IsConfirmed;
        }

        private struct PredictedObject
        {
            public EventKey       EventKey;
            public AuraViewObjectNode ViewObject;
        }

        private struct DespawnedObject
        {
            public AuraViewObjectNode ViewObject;
            public double          DestroyTime;
        }
    }
}
