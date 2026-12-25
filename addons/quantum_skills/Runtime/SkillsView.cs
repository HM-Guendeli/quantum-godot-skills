namespace Quantum.Addons.Skills
{
    using System.Collections.Generic;
    using Godot;
    using Quantum;
    using Quantum.Collections;

    /// <summary>
    /// Node of an entity view scene, next to its <see cref="QuantumEntityView"/>, that spawns view objects for the skills of its entity. The scenes are assigned in <see cref="SkillConfig.ViewObjects"/>.
    /// A scene is spawned when the skill raises the event selected in <see cref="SkillViewObject.SpawnEvent"/>.
    /// A scene spawned on the <c>Triggered</c> or <c>Activated</c> event with <see cref="SkillViewObject.AutoDespawn"/> is despawned once a verified frame confirms that the skill has ended.
    /// Other objects are not tracked after their event is confirmed.
    /// Objects are spawned from <see cref="Pool"/> if it is set, otherwise they are instantiated and destroyed.
    /// Scripts that react to skill events subscribe to <see cref="SkillTriggered"/> and the other skill events of this view, which pass the phase of each event.
    /// </summary>
    /// <remarks>
    /// Quantum Godot: a port of the Unity component of the same name on <see cref="IEntityViewListener"/>. "Prefab" in the code is the config's <see cref="SkillViewObject"/> entry
    /// (the spawn settings and the scene), the spawned instance is a <see cref="SkillViewObjectNode"/>. Main thread, inside <c>Service()</c>.
    /// </remarks>
    [GlobalClass]
    public unsafe sealed partial class SkillsView : Node, IEntityViewListener
    {
        /// <summary>
        /// Pool the view objects are spawned from and returned to. If not set, objects are instantiated and destroyed.
        /// Set it before the game starts. A despawned object is returned to the current pool once its <see cref="SkillViewObject.DestroyDelay"/> has passed.
        /// </summary>
        public static IViewObjectPool<SkillViewObjectNode> Pool;

        /// <summary>
        /// Raised for every <c>Triggered</c> event of a skill of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event SkillTriggeredHandler SkillTriggered;

        /// <summary>
        /// Raised for every <c>Activated</c> event of a skill of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event SkillActivatedHandler SkillActivated;

        /// <summary>
        /// Raised for every <c>Deactivated</c> event of a skill of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event SkillDeactivatedHandler SkillDeactivated;

        /// <summary>
        /// Raised for every <c>Interrupted</c> event of a skill of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event SkillInterruptedHandler SkillInterrupted;

        /// <summary>
        /// Raised for every <c>Replenished</c> event of a skill of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event SkillReplenishedHandler SkillReplenished;

        /// <summary>
        /// Raised for every <c>Refreshed</c> event of a skill of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event SkillRefreshedHandler SkillRefreshed;

        /// <summary>
        /// Raised for every <c>Failed</c> event of a skill of the entity, after the view spawned or despawned its objects. See <see cref="EEventPhase"/> for the order of the calls.
        /// </summary>
        public event SkillFailedHandler SkillFailed;

        /// <summary>
        /// Node the objects are spawned at and, with <see cref="SkillViewObject.AttachToOwner"/>, parented to. If not set, the <see cref="QuantumEntityView.Target"/> of the entity view.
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
        /// Synchronizes the objects of activating and active skills with the verified frame. Objects of skills that already ended are despawned and missing objects are spawned.
        /// Only scenes spawned on the <c>Triggered</c> or <c>Activated</c> event with <see cref="SkillViewObject.AutoDespawn"/> are affected.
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

            bool hasSkills = frame.Unsafe.TryGetPointer(EntityRef, out Skills* skills);

            for (int i = _activeObjects.Count - 1; i >= 0; --i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.IsConfirmed == false)
                    continue;
                if (hasSkills && skills->HasSkill(frame, activeObject.SkillRef))
                    continue;

                _activeObjects.RemoveAt(i);

                DeinitializeViewObject(activeObject.ViewObject, EDespawnReason.Deactivated);
            }

            if (hasSkills == false)
                return;

            QList<Skill> activeSkills = frame.ResolveList(skills->Active);
            for (int i = 0, count = activeSkills.Count; i < count; ++i)
            {
                Skill* skill = activeSkills.GetPointer(i);
                if (skill->IsDestroyed)
                    continue;

                SkillConfig skillConfig = frame.FindAsset<SkillConfig>(skill->Config);
                if (skillConfig != null)
                {
                    UpdateActiveObjects(default, ESkillEvent.None, skill->Reference, skillConfig, skill->State);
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
                Log.Error($"{nameof(SkillsView)} {GetPath()}: the {nameof(QuantumEntityView.Target)} of the entity view is not a {nameof(Node3D)} and {nameof(SpawnRoot)} is not set, no view objects are spawned.");
            }

            _gameFilter ??= game => game == Game;

            // The simulation can run while the tree is paused. A missed event or confirmation would leave its objects behind, so the handlers are always called.
            QuantumCallback.Subscribe<CallbackGameResynced>(this, OnGameResynced, _gameFilter, onlyWhileProcessing: false);
            QuantumCallback.Subscribe<CallbackEventCanceled>(this, OnEventCanceled, _gameFilter, onlyWhileProcessing: false);
            QuantumCallback.Subscribe<CallbackEventConfirmed>(this, OnEventConfirmed, _gameFilter, onlyWhileProcessing: false);

            QuantumEvent.Subscribe<EventSkillTriggered>(this, OnSkillTriggered, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventSkillActivated>(this, OnSkillActivated, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventSkillDeactivated>(this, OnSkillDeactivated, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventSkillInterrupted>(this, OnSkillInterrupted, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventSkillReplenished>(this, OnSkillReplenished, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventSkillRefreshed>(this, OnSkillRefreshed, _gameFilter, onlyWhileProcessing: false);
            QuantumEvent.Subscribe<EventSkillFailed>(this, OnSkillFailed, _gameFilter, onlyWhileProcessing: false);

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
            CancelSkillEvent(callback.EventKey);
        }

        private void OnEventConfirmed(CallbackEventConfirmed callback)
        {
            ConfirmSkillEvent(callback.EventKey);
        }

        private void ProcessSkillEvent(EventSkillEvent skillEvent, ESkillEvent eventType, SkillResult result, int charges)
        {
            if (IsActive == false)
                return;
            if (skillEvent.Skill.Owner != EntityRef)
                return;

            SkillConfig skillConfig = skillEvent.Config;

            PendingEvent pendingEvent = new PendingEvent()
            {
                EventKey    = skillEvent,
                EventType   = eventType,
                SkillRef    = skillEvent.Skill,
                SkillConfig = skillConfig,
                Result      = result,
                Charges     = charges
            };

            _pendingEvents.Add(pendingEvent);

            if (HasViewObjects(skillConfig))
            {
                if (eventType == ESkillEvent.Deactivated || eventType == ESkillEvent.Interrupted)
                {
                    MarkExpiringObjects(skillEvent, skillEvent.Skill);
                }

                SpawnActiveObjects(skillEvent, eventType, skillEvent.Skill, skillConfig);
                SpawnEventObjects(skillEvent, eventType, skillEvent.Skill, skillConfig, ESpawnFrame.Predicted);
            }

            RaiseSkillEvent(pendingEvent, EEventPhase.Predicted);

            if (skillEvent.Synced)
            {
                ConfirmSkillEvent(skillEvent);
            }
        }

        private void ConfirmSkillEvent(EventKey eventKey)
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

            for (int i = _activeObjects.Count - 1; i >= 0; --i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.IsExpiring && activeObject.EventKey.Equals(eventKey))
                {
                    _activeObjects.RemoveAt(i);

                    DeinitializeViewObject(activeObject.ViewObject, EDespawnReason.Deactivated);
                }
            }

            if (HasViewObjects(pendingEvent.SkillConfig))
            {
                SpawnEventObjects(pendingEvent.EventKey, pendingEvent.EventType, pendingEvent.SkillRef, pendingEvent.SkillConfig, ESpawnFrame.Verified);
                UpdateActiveObjects(pendingEvent.EventKey, pendingEvent.EventType, pendingEvent.SkillRef, pendingEvent.SkillConfig, GetSkillState(VerifiedFrame, pendingEvent.SkillRef));
            }

            RaiseSkillEvent(pendingEvent, EEventPhase.Verified);
        }

        private void CancelSkillEvent(EventKey eventKey)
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
                else if (activeObject.IsExpiring && activeObject.EventKey.Equals(eventKey))
                {
                    activeObject.IsExpiring = false;
                    _activeObjects[i] = activeObject;
                }
            }

            RaiseSkillEvent(pendingEvent, EEventPhase.Canceled);
        }

        private void RaiseSkillEvent(PendingEvent pendingEvent, EEventPhase eventPhase)
        {
            try
            {
                switch (pendingEvent.EventType)
                {
                    case ESkillEvent.Triggered:
                        if (SkillTriggered != null)
                        {
                            SkillTriggered.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.SkillRef, pendingEvent.SkillConfig);
                        }
                        break;
                    case ESkillEvent.Activated:
                        if (SkillActivated != null)
                        {
                            SkillActivated.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.SkillRef, pendingEvent.SkillConfig);
                        }
                        break;
                    case ESkillEvent.Deactivated:
                        if (SkillDeactivated != null)
                        {
                            SkillDeactivated.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.SkillRef, pendingEvent.SkillConfig);
                        }
                        break;
                    case ESkillEvent.Interrupted:
                        if (SkillInterrupted != null)
                        {
                            SkillInterrupted.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.SkillRef, pendingEvent.SkillConfig, pendingEvent.Result);
                        }
                        break;
                    case ESkillEvent.Replenished:
                        if (SkillReplenished != null)
                        {
                            SkillReplenished.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.SkillRef, pendingEvent.SkillConfig, pendingEvent.Charges);
                        }
                        break;
                    case ESkillEvent.Refreshed:
                        if (SkillRefreshed != null)
                        {
                            SkillRefreshed.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.SkillRef, pendingEvent.SkillConfig);
                        }
                        break;
                    case ESkillEvent.Failed:
                        if (SkillFailed != null)
                        {
                            SkillFailed.Invoke(pendingEvent.EventKey, eventPhase, pendingEvent.SkillRef, pendingEvent.SkillConfig, pendingEvent.Result);
                        }
                        break;
                }
            }
            catch (System.Exception exception)
            {
                Log.Exception(exception);
            }
        }

        private void SpawnActiveObjects(EventKey eventKey, ESkillEvent eventType, SkillRef skillRef, SkillConfig skillConfig)
        {
            for (int i = 0, count = skillConfig.ViewObjects.Length; i < count; ++i)
            {
                SkillViewObject prefab = skillConfig.ViewObjects[i];
                if (prefab == null)
                    continue;
                if (prefab.SpawnEvent != eventType)
                    continue;
                if (prefab.AutoDespawn == false || prefab.SupportsAutoDespawn == false)
                    continue;
                if (prefab.SpawnFrame == ESpawnFrame.Verified)
                    continue;

                int index = FindActiveObjectIndex(skillRef, prefab, false);
                if (index >= 0)
                {
                    ActiveObject existingObject = _activeObjects[index];
                    existingObject.EventKey = eventKey;
                    _activeObjects[index] = existingObject;

                    continue;
                }

                index = FindActiveObjectIndex(skillRef, prefab, true);
                if (index >= 0 && _activeObjects[index].IsExpiring == false)
                    continue;

                ActiveObject activeObject = new ActiveObject()
                {
                    EventKey    = eventKey,
                    SkillRef    = skillRef,
                    Prefab      = prefab,
                    ViewObject  = InitializeViewObject(skillRef, skillConfig, prefab),
                    IsConfirmed = false
                };

                _activeObjects.Add(activeObject);
            }
        }

        private void UpdateActiveObjects(EventKey eventKey, ESkillEvent eventType, SkillRef skillRef, SkillConfig skillConfig, ESkillState skillState)
        {
            for (int i = 0, count = skillConfig.ViewObjects.Length; i < count; ++i)
            {
                SkillViewObject prefab = skillConfig.ViewObjects[i];
                if (prefab == null)
                    continue;
                if (prefab.AutoDespawn == false || prefab.SupportsAutoDespawn == false)
                    continue;

                if (IsActiveInState(prefab, skillState))
                {
                    int confirmedIndex   = FindActiveObjectIndex(skillRef, prefab, true);
                    int unconfirmedIndex = FindActiveObjectIndex(skillRef, prefab, false);

                    if (unconfirmedIndex >= 0 && (confirmedIndex < 0 || _activeObjects[unconfirmedIndex].EventKey.Equals(eventKey)))
                    {
                        ActiveObject startedObject = _activeObjects[unconfirmedIndex];
                        startedObject.IsConfirmed = true;
                        _activeObjects[unconfirmedIndex] = startedObject;

                        if (confirmedIndex >= 0)
                        {
                            ActiveObject endedObject = _activeObjects[confirmedIndex];

                            _activeObjects.RemoveAt(confirmedIndex);

                            DeinitializeViewObject(endedObject.ViewObject, EDespawnReason.Deactivated);
                        }
                    }
                    else if (confirmedIndex < 0)
                    {
                        ActiveObject activeObject = new ActiveObject()
                        {
                            EventKey    = eventKey,
                            SkillRef    = skillRef,
                            Prefab      = prefab,
                            ViewObject  = InitializeViewObject(skillRef, skillConfig, prefab),
                            IsConfirmed = true
                        };

                        _activeObjects.Add(activeObject);
                    }

                    continue;
                }

                bool hasObject = false;

                for (int j = _activeObjects.Count - 1; j >= 0; --j)
                {
                    ActiveObject activeObject = _activeObjects[j];
                    if (activeObject.SkillRef == skillRef && activeObject.Prefab == prefab)
                    {
                        hasObject = true;

                        if (activeObject.IsConfirmed || activeObject.EventKey.Equals(eventKey))
                        {
                            _activeObjects.RemoveAt(j);

                            DeinitializeViewObject(activeObject.ViewObject, EDespawnReason.Deactivated);
                        }
                    }
                }

                if (hasObject == false && prefab.SpawnEvent == eventType && prefab.SpawnFrame == ESpawnFrame.Verified)
                {
                    SkillViewObjectNode viewObject = InitializeViewObject(skillRef, skillConfig, prefab);
                    DeinitializeViewObject(viewObject, EDespawnReason.Deactivated);
                }
            }
        }

        private void MarkExpiringObjects(EventKey eventKey, SkillRef skillRef)
        {
            for (int i = 0, count = _activeObjects.Count; i < count; ++i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.SkillRef == skillRef && activeObject.IsConfirmed && activeObject.IsExpiring == false)
                {
                    activeObject.EventKey   = eventKey;
                    activeObject.IsExpiring = true;

                    _activeObjects[i] = activeObject;
                }
            }
        }

        private void SpawnEventObjects(EventKey eventKey, ESkillEvent eventType, SkillRef skillRef, SkillConfig skillConfig, ESpawnFrame spawnFrame)
        {
            for (int i = 0, count = skillConfig.ViewObjects.Length; i < count; ++i)
            {
                SkillViewObject prefab = skillConfig.ViewObjects[i];
                if (prefab == null)
                    continue;
                if (prefab.SpawnEvent != eventType || prefab.SpawnFrame != spawnFrame)
                    continue;
                if (prefab.AutoDespawn && prefab.SupportsAutoDespawn)
                    continue;

                SkillViewObjectNode viewObject = InitializeViewObject(skillRef, skillConfig, prefab);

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

        private int FindActiveObjectIndex(SkillRef skillRef, SkillViewObject prefab, bool isConfirmed)
        {
            for (int i = 0, count = _activeObjects.Count; i < count; ++i)
            {
                ActiveObject activeObject = _activeObjects[i];
                if (activeObject.SkillRef == skillRef && activeObject.Prefab == prefab && activeObject.IsConfirmed == isConfirmed)
                    return i;
            }

            return -1;
        }

        private ESkillState GetSkillState(Frame frame, SkillRef skillRef)
        {
            if (frame == null)
                return ESkillState.None;
            if (frame.Unsafe.TryGetPointer(EntityRef, out Skills* skills) == false)
                return ESkillState.None;
            if (skills->TryGetSkill(frame, skillRef, out Skill* skill) == false)
                return ESkillState.None;

            return skill->State;
        }

        private SkillViewObjectNode InitializeViewObject(SkillRef skillRef, SkillConfig skillConfig, SkillViewObject prefab)
        {
            if (_root == null)
                return null;

            PackedScene scene = ViewObjectScenes.Get(prefab.Scene, skillConfig);
            if (scene == null)
                return null;

            // An unattached object is a child of the manager, a plain node, so its transform is in world space and it does not outlive the level.
            Node                parent    = prefab.AttachToOwner ? _root : _view.Manager;
            Godot.Transform3D   transform = prefab.AttachToOwner ? Godot.Transform3D.Identity : _root.GlobalTransform.Orthonormalized();
            SkillViewObjectNode viewObject = Pool != null ? Pool.Get(scene, transform, parent) : ViewObjectScenes.Instantiate<SkillViewObjectNode>(scene, transform, parent);
            if (viewObject == null)
                return null;

            viewObject.Released = OnViewObjectReleased;
            viewObject.Initialize(Game, skillRef, skillConfig, prefab);

            return viewObject.IsSpawned ? viewObject : null;
        }

        private void DeinitializeViewObject(SkillViewObjectNode viewObject, EDespawnReason reason)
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

        private void OnViewObjectReleased(SkillViewObjectNode viewObject)
        {
            // The pool can give the object to another skill, so nothing here may refer to it. An active entry stays, or the object would spawn again.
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

        private void DestroyViewObject(SkillViewObjectNode viewObject)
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

        private static bool IsActiveInState(SkillViewObject prefab, ESkillState skillState)
        {
            if (prefab.SpawnEvent == ESkillEvent.Triggered)
                return skillState == ESkillState.Activating || skillState == ESkillState.Active;

            return skillState == ESkillState.Active;
        }

        private static bool HasViewObjects(SkillConfig skillConfig)
        {
            return ReferenceEquals(skillConfig, null) == false && skillConfig.ViewObjects.Length > 0;
        }

        private void OnSkillTriggered  (EventSkillTriggered   skillEvent) { ProcessSkillEvent(skillEvent, ESkillEvent.Triggered,   default,            0);                  }
        private void OnSkillActivated  (EventSkillActivated   skillEvent) { ProcessSkillEvent(skillEvent, ESkillEvent.Activated,   default,            0);                  }
        private void OnSkillDeactivated(EventSkillDeactivated skillEvent) { ProcessSkillEvent(skillEvent, ESkillEvent.Deactivated, default,            0);                  }
        private void OnSkillInterrupted(EventSkillInterrupted skillEvent) { ProcessSkillEvent(skillEvent, ESkillEvent.Interrupted, skillEvent.Result, 0);                  }
        private void OnSkillReplenished(EventSkillReplenished skillEvent) { ProcessSkillEvent(skillEvent, ESkillEvent.Replenished, default,            skillEvent.Charges); }
        private void OnSkillRefreshed  (EventSkillRefreshed   skillEvent) { ProcessSkillEvent(skillEvent, ESkillEvent.Refreshed,   default,            0);                  }
        private void OnSkillFailed     (EventSkillFailed      skillEvent) { ProcessSkillEvent(skillEvent, ESkillEvent.Failed,      skillEvent.Result, 0);                  }

        /// <summary>
        /// Handles the <see cref="SkillTriggered"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        public delegate void SkillTriggeredHandler(EventKey eventKey, EEventPhase eventPhase, SkillRef skillRef, SkillConfig skillConfig);

        /// <summary>
        /// Handles the <see cref="SkillActivated"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        public delegate void SkillActivatedHandler(EventKey eventKey, EEventPhase eventPhase, SkillRef skillRef, SkillConfig skillConfig);

        /// <summary>
        /// Handles the <see cref="SkillDeactivated"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        public delegate void SkillDeactivatedHandler(EventKey eventKey, EEventPhase eventPhase, SkillRef skillRef, SkillConfig skillConfig);

        /// <summary>
        /// Handles the <see cref="SkillInterrupted"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="result">Reason of the interruption.</param>
        public delegate void SkillInterruptedHandler(EventKey eventKey, EEventPhase eventPhase, SkillRef skillRef, SkillConfig skillConfig, SkillResult result);

        /// <summary>
        /// Handles the <see cref="SkillReplenished"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="charges">Charges of the skill after the replenishment.</param>
        public delegate void SkillReplenishedHandler(EventKey eventKey, EEventPhase eventPhase, SkillRef skillRef, SkillConfig skillConfig, int charges);

        /// <summary>
        /// Handles the <see cref="SkillRefreshed"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        public delegate void SkillRefreshedHandler(EventKey eventKey, EEventPhase eventPhase, SkillRef skillRef, SkillConfig skillConfig);

        /// <summary>
        /// Handles the <see cref="SkillFailed"/> event.
        /// </summary>
        /// <param name="eventKey">Key of the Quantum event, the same in every phase of one event.</param>
        /// <param name="eventPhase">Phase of the event.</param>
        /// <param name="skillRef">Reference of the skill.</param>
        /// <param name="skillConfig">Config of the skill.</param>
        /// <param name="result">Reason of the failure.</param>
        public delegate void SkillFailedHandler(EventKey eventKey, EEventPhase eventPhase, SkillRef skillRef, SkillConfig skillConfig, SkillResult result);

        private struct PendingEvent
        {
            public EventKey    EventKey;
            public ESkillEvent EventType;
            public SkillRef    SkillRef;
            public SkillConfig SkillConfig;
            public SkillResult Result;
            public int         Charges;
        }

        private struct ActiveObject
        {
            public EventKey        EventKey;
            public SkillRef        SkillRef;
            public SkillViewObject Prefab;
            public SkillViewObjectNode ViewObject;
            public bool            IsConfirmed;
            public bool            IsExpiring;
        }

        private struct PredictedObject
        {
            public EventKey        EventKey;
            public SkillViewObjectNode ViewObject;
        }

        private struct DespawnedObject
        {
            public SkillViewObjectNode ViewObject;
            public double           DestroyTime;
        }
    }
}
