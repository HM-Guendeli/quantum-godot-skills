namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// Main script of a view prefab that <c>SkillsView</c> spawns when a skill raises the selected event. The prefab is assigned in <see cref="SkillConfig.ViewObjects"/>.
    /// An object that is not despawned automatically (<see cref="AutoDespawn"/> set to false) has to destroy itself.
    /// </summary>
#if QUANTUM_UNITY
    public partial class SkillViewObject: UnityEngine.MonoBehaviour
#else
    // Quantum Godot: serializable outside Unity, so the codec stores the config's ViewObjects entries
    // (the spawn settings below plus the scene to spawn). The view side is SkillsView/AurasView in addons/quantum_skills.
    [System.Serializable]
    public partial class SkillViewObject
#endif
    {
#if !QUANTUM_UNITY
        /// <summary>
        /// Quantum Godot: the scene spawned for this entry, as a "uid://" (or "res://") path. View only, never read by the simulation.
        /// </summary>
        [InspectorTooltip("Scene spawned for this entry (uid:// or res:// path).")]
        public string Scene;

#endif
        /// <summary>
        /// Skill event the object is spawned on.
        /// </summary>
        [InspectorTooltip("None - The object is not spawned.\nTriggered - The object is spawned when the skill is triggered.\nActivated - The object is spawned when the skill becomes active, after the skill's `Activation Time`.\nDeactivated - The object is spawned when the skill stops being active.\nInterrupted - The object is spawned when the skill is interrupted while activating or active.\nReplenished - The object is spawned when the skill gains charges.\nRefreshed - The object is spawned when the cooldown of the skill finishes.\nFailed - The object is spawned when an attempt to activate the skill fails.")]
        public ESkillEvent SpawnEvent = ESkillEvent.Activated;

        /// <summary>
        /// Type of frame the spawn is based on.
        /// </summary>
        [InspectorTooltip(default, true, true)]
        public ESpawnFrame SpawnFrame = ESpawnFrame.Predicted;

        /// <summary>
        /// Time in seconds the object stays in the scene after it is despawned because the predicted event it was spawned on was canceled, before it is destroyed.
        /// It can be used to fade out visual effects of a wrong prediction.
        /// If the entity view of the owner is deactivated, the object disappears immediately without waiting.
        /// An object that is not despawned automatically can still destroy itself during this time. Used only with a predicted <see cref="SpawnFrame"/>.
        /// </summary>
        [EnableIf(nameof(SupportsCancelTime)), InspectorTooltip]
        public float CancelTime;

        /// <summary>
        /// The object is despawned automatically once a verified frame confirms that the skill has ended.
        /// An object spawned on <c>Triggered</c> exists while the skill is activating or active, an object spawned on <c>Activated</c> exists while the skill is active.
        /// If disabled, the object is not despawned when the skill ends and has to destroy itself. Used only if <see cref="SpawnEvent"/> is set to <c>Triggered</c> or <c>Activated</c>.
        /// If the skill has already ended when the event is confirmed, the object is spawned and despawned right away.
        /// </summary>
        [EnableIf(nameof(SupportsAutoDespawn)), InspectorTooltip]
        public bool AutoDespawn;

        /// <summary>
        /// Time in seconds the object stays in the scene after its despawn starts, before it is destroyed.
        /// The delay can be used as extra time to fade out visual effects.
        /// If the entity view of the owner is deactivated, the object disappears immediately without waiting for the delay.
        /// An object spawned by a wrong prediction uses <see cref="CancelTime"/> instead. Used only with <see cref="AutoDespawn"/>.
        /// </summary>
        [EnableIf(nameof(AutoDespawn)), InspectorTooltip]
        public float DestroyDelay;

        /// <summary>
        /// The object is parented to the view of the skill owner. If disabled, the object is spawned at the position and rotation of the owner without a parent.
        /// </summary>
        [InspectorTooltip]
        public bool AttachToOwner = true;

        /// <summary>
        /// Quantum game the skill belongs to. Use it to get a frame and read the state of the skill.
        /// </summary>
        public QuantumGame Game { get; private set; }

        /// <summary>
        /// Reference of the skill owner entity the object was spawned for.
        /// </summary>
        public EntityRef Owner => Skill.Owner;

        /// <summary>
        /// Reference of the skill the object was spawned for.
        /// </summary>
        public SkillRef Skill { get; private set; }

        /// <summary>
        /// Config of the skill the object was spawned for.
        /// </summary>
        public SkillConfig Config { get; private set; }

        /// <summary>
        /// True while the object is spawned, which is from <see cref="Initialize"/> until <see cref="Deinitialize"/> or until the object is destroyed.
        /// A despawned object still exists until it is destroyed or returned to its pool after <see cref="DestroyDelay"/> or <see cref="CancelTime"/>.
        /// </summary>
        public bool IsSpawned { get; private set; }

        /// <summary>
        /// True if <see cref="AutoDespawn"/> can be used with the selected <see cref="SpawnEvent"/>.
        /// </summary>
        public bool SupportsAutoDespawn => SpawnEvent == ESkillEvent.Triggered || SpawnEvent == ESkillEvent.Activated;

        /// <summary>
        /// True if <see cref="CancelTime"/> is used with the selected <see cref="SpawnFrame"/>.
        /// </summary>
        public bool SupportsCancelTime => SpawnFrame == ESpawnFrame.Predicted;

        /// <summary>
        /// Raised after the object is initialized.
        /// </summary>
        public event InitializedEventHandler Initialized;

        /// <summary>
        /// Raised when the object starts despawning. The object is destroyed or returned to its pool after the delay passed to the handler.
        /// </summary>
        public event DeinitializedEventHandler Deinitialized;

        /// <summary>
        /// Gets the current state of the skill.
        /// </summary>
        /// <param name="skill">Copy of the skill state.</param>
        /// <param name="frame">Quantum simulation frame the skill is read from. If not set, the predicted frame of the <see cref="Game"/> is used.</param>
        /// <returns>True if the skill exists in the frame.</returns>
        public unsafe bool TryGetSkill(out Quantum.Skill skill, Frame frame = null)
        {
            if (frame == null && Game != null && Game.Frames != null)
            {
                frame = Game.Frames.Predicted;
            }

            if (frame != null && frame.Unsafe.TryGetPointer(Skill.Owner, out Skills* skills))
            {
                if (skills->TryGetSkill(frame, Skill, out Quantum.Skill* skillPointer))
                {
                    skill = *skillPointer;
                    return true;
                }
            }

            skill = default;
            return false;
        }

        /// <summary>
        /// Assigns the Quantum game and skill related properties to the object and raises <see cref="Initialized"/>.
        /// </summary>
        /// <param name="game">Quantum game the skill belongs to.</param>
        /// <param name="skill">Reference of the skill.</param>
        /// <param name="config">Config of the skill.</param>
        public void Initialize(QuantumGame game, SkillRef skill, SkillConfig config)
        {
            Game      = game;
            Skill     = skill;
            Config    = config;
            IsSpawned = true;

            if (Initialized != null)
            {
                try
                {
                    Initialized.Invoke();
                }
                catch (System.Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        /// <summary>
        /// Marks the object as despawned and raises <see cref="Deinitialized"/>. The object itself is destroyed or returned to its pool <paramref name="delay"/> seconds later.
        /// </summary>
        /// <param name="reason">Reason the object is despawned.</param>
        /// <param name="delay">Time in seconds until the object is destroyed or returned to its pool. Zero if it disappears immediately.</param>
        public void Deinitialize(EDespawnReason reason, float delay)
        {
            if (IsSpawned == false)
                return;

            IsSpawned = false;

            if (Deinitialized != null)
            {
                try
                {
                    Deinitialized.Invoke(reason, delay);
                }
                catch (System.Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        private void OnDestroy()
        {
            IsSpawned = false;
        }

        /// <summary>
        /// Handler of <see cref="Initialized"/>.
        /// </summary>
        public delegate void InitializedEventHandler();

        /// <summary>
        /// Handler of <see cref="Deinitialized"/>.
        /// </summary>
        /// <param name="reason">Reason the object is despawned.</param>
        /// <param name="delay">Time in seconds until the object is destroyed or returned to its pool. Zero if it disappears immediately.</param>
        public delegate void DeinitializedEventHandler(EDespawnReason reason, float delay);
    }
}
