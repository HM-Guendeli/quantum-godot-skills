namespace Quantum.Addons.Skills
{
    using Godot;
    using Quantum;

    /// <summary>
    /// Root node of a scene that <see cref="SkillsView"/> spawns for a skill. The scene is assigned in <see cref="SkillConfig.ViewObjects"/>, with the spawn settings of the <see cref="SkillViewObject"/> entry.
    /// An object that is not despawned automatically (<see cref="SkillViewObject.AutoDespawn"/> set to false) has to call <see cref="Release"/> when it is finished.
    /// Children subscribe to <see cref="Initialized"/> in <c>_Ready</c>, which runs before the event is raised. A pooled object raises it again on each spawn, without another <c>_Ready</c>.
    /// </summary>
    /// <remarks>
    /// Quantum Godot: the runtime half of Unity's <c>SkillViewObject</c> component. The settings half is the config's <see cref="Entry"/>.
    /// </remarks>
    [GlobalClass]
    public partial class SkillViewObjectNode : Node3D
    {
        /// <summary>
        /// Quantum game the skill belongs to. Use it to get a frame and read the state of the skill.
        /// </summary>
        public QuantumGame Game { get; private set; }

        /// <summary>
        /// Reference of the skill owner entity the object was spawned for (<c>Owner</c> in Unity, which is another property of a Godot node).
        /// </summary>
        public EntityRef OwnerEntity => Skill.Owner;

        /// <summary>
        /// Reference of the skill the object was spawned for.
        /// </summary>
        public SkillRef Skill { get; private set; }

        /// <summary>
        /// Config of the skill the object was spawned for.
        /// </summary>
        public SkillConfig Config { get; private set; }

        /// <summary>
        /// Entry of <see cref="SkillConfig.ViewObjects"/> the object was spawned for, with its spawn settings.
        /// </summary>
        public SkillViewObject Entry { get; private set; }

        /// <summary>
        /// True while the object is spawned, which is from <see cref="Initialize"/> until <see cref="Deinitialize"/>.
        /// A despawned object still exists until it is freed or returned to its pool after <see cref="SkillViewObject.DestroyDelay"/> or <see cref="SkillViewObject.CancelTime"/>.
        /// </summary>
        public bool IsSpawned { get; private set; }

        /// <summary>
        /// Raised after the object is initialized.
        /// </summary>
        public event InitializedEventHandler Initialized;

        /// <summary>
        /// Raised when the object starts despawning. The object is freed or returned to its pool after the delay passed to the handler.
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
        /// <param name="entry">Entry of the config's view objects.</param>
        public void Initialize(QuantumGame game, SkillRef skill, SkillConfig config, SkillViewObject entry)
        {
            Game      = game;
            Skill     = skill;
            Config    = config;
            Entry     = entry;
            IsSpawned = true;

            try
            {
                Initialized?.Invoke();
            }
            catch (System.Exception exception)
            {
                Log.Exception(exception);
            }
        }

        /// <summary>
        /// Marks the object as despawned and raises <see cref="Deinitialized"/>. The object itself is freed or returned to its pool <paramref name="delay"/> seconds later.
        /// </summary>
        /// <param name="reason">Reason the object is despawned.</param>
        /// <param name="delay">Time in seconds until the object is freed or returned to its pool. Zero if it disappears immediately.</param>
        public void Deinitialize(EDespawnReason reason, float delay)
        {
            if (IsSpawned == false)
                return;

            IsSpawned = false;

            try
            {
                Deinitialized?.Invoke(reason, delay);
            }
            catch (System.Exception exception)
            {
                Log.Exception(exception);
            }
        }

        /// <summary>
        /// Returns the object to its pool, or frees it without one. For objects that end on their own. Does nothing if the object is already despawned.
        /// </summary>
        public void Release()
        {
            if (IsSpawned == false)
                return;

            IsSpawned = false;

            if (Released != null)
            {
                Released(this);
            }
            else
            {
                QueueFree();
            }
        }

        /// <summary>
        /// Set by the view that spawned the object.
        /// </summary>
        internal System.Action<SkillViewObjectNode> Released;

        /// <summary>
        /// Handler of <see cref="Initialized"/>.
        /// </summary>
        public delegate void InitializedEventHandler();

        /// <summary>
        /// Handler of <see cref="Deinitialized"/>.
        /// </summary>
        /// <param name="reason">Reason the object is despawned.</param>
        /// <param name="delay">Time in seconds until the object is freed or returned to its pool. Zero if it disappears immediately.</param>
        public delegate void DeinitializedEventHandler(EDespawnReason reason, float delay);
    }
}
