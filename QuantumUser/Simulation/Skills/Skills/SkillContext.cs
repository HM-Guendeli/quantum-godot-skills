namespace Quantum.Addons.Skills
{
    using Photon.Deterministic;
    using Quantum;

    /// <summary>
    /// Context passed to skill conditions and actions. Provides the frame, the owner and the skill being processed.
    /// </summary>
    /// <remarks>
    /// Instances are pooled and valid only during the call they are passed to.
    /// The class is partial, implement the InitializeUser and ResetUser partial methods to manage custom members.
    /// </remarks>
    public unsafe sealed partial class SkillContext
    {
        /// <summary>
        /// Quantum simulation frame the skill is processed in.
        /// </summary>
        public Frame Frame => _frame;

        /// <summary>
        /// Entity that owns the skill.
        /// </summary>
        public EntityRef Owner => _owner;

        /// <summary>
        /// Config of the skill.
        /// </summary>
        public SkillConfig Config => _config;

        /// <summary>
        /// Pointer to the skill.
        /// </summary>
        public Skill* Skill => _skill;

        /// <summary>
        /// Scale applied to the frame delta time when the timers of the skill advance. The default is 1 and can be changed in InitializeUser.
        /// </summary>
        public FP TimeScale => _timeScale;

        /// <summary>
        /// Frame delta time multiplied by <see cref="TimeScale"/>.
        /// </summary>
        public FP ScaledDeltaTime => _frame.DeltaTime * _timeScale;

        /// <summary>
        /// True while the skill is being triggered or activated, which covers the condition checks and the <c>Trigger</c> and <c>Activate</c> actions of a real activation.
        /// False otherwise, for example if the conditions are only checked without activating the skill.
        /// </summary>
        public bool IsActivationPass => _isActivationPass;

        /// <summary>
        /// True if the conditions are checked only for a preview, for example to show in the UI whether the skill can be activated.
        /// Conditions can use it to skip checks that are meaningful only for a real activation.
        /// Conditions must not modify the Quantum state during a preview query.
        /// </summary>
        public bool IsPreviewQuery => _isPreviewQuery;

        private Frame       _frame;
        private EntityRef   _owner;
        private SkillConfig _config;
        private Skill*      _skill;
        private FP          _timeScale = FP._1;
        private bool        _isActivationPass;
        private bool        _isPreviewQuery;

        /// <summary>
        /// Returns the data entity of the skill, or <see cref="EntityRef.None"/> if it has not been created yet.
        /// </summary>
        /// <returns>Data entity of the skill, or <see cref="EntityRef.None"/>.</returns>
        public EntityRef GetSkillDataEntity()
        {
            return GetSkillDataEntity(false);
        }

        /// <summary>
        /// Returns the data entity of the skill.
        /// </summary>
        /// <param name="createIfNotExist">Creates the data entity if it does not exist.</param>
        /// <returns>Data entity of the skill, or <see cref="EntityRef.None"/> if it does not exist and was not created.</returns>
        internal EntityRef GetSkillDataEntity(bool createIfNotExist)
        {
            if (createIfNotExist && (_skill->DataEntity.IsValid == false || _frame.Exists(_skill->DataEntity) == false))
            {
                _skill->DataEntity = Frame.Create();
            }

            return _skill->DataEntity;
        }

        /// <summary>
        /// Returns a component stored on the data entity of the skill, or null if the entity or the component does not exist.
        /// </summary>
        /// <typeparam name="T">Type of the component.</typeparam>
        /// <returns>Pointer to the component, or null.</returns>
        public T* GetSkillData<T>() where T : unmanaged, IComponent
        {
            if (_skill->DataEntity.IsValid == false || _frame.Exists(_skill->DataEntity) == false)
                return default;

            if (_frame.Unsafe.TryGetPointer(_skill->DataEntity, out T* component))
                return component;

            return default;
        }

        /// <summary>
        /// Returns a component stored on the data entity of the skill. The data entity and the component are created if they do not exist.
        /// </summary>
        /// <typeparam name="T">Type of the component.</typeparam>
        /// <returns>Pointer to the component.</returns>
        internal T* GetOrAddSkillData<T>() where T : unmanaged, IComponent
        {
            if (_skill->DataEntity.IsValid == false || _frame.Exists(_skill->DataEntity) == false)
            {
                _skill->DataEntity = Frame.Create();
            }

            _frame.AddOrGet(_skill->DataEntity, out T* component);
            return component;
        }

        /// <summary>
        /// Gets a component stored on the data entity of the skill.
        /// </summary>
        /// <typeparam name="T">Type of the component.</typeparam>
        /// <param name="component">Pointer to the component, or null if it was not found.</param>
        /// <returns>True if the skill has a data entity with the component.</returns>
        public bool TryGetSkillData<T>(out T* component) where T : unmanaged, IComponent
        {
            if (_skill->DataEntity.IsValid == false || _frame.Exists(_skill->DataEntity) == false)
            {
                component = default;
                return false;
            }

            return _frame.Unsafe.TryGetPointer(_skill->DataEntity, out component);
        }

        /// <summary>
        /// Returns the <see cref="Skills"/> component of the owner.
        /// </summary>
        /// <returns>Pointer to the <see cref="Skills"/> component.</returns>
        public Skills* GetSkills() => _frame.Unsafe.GetPointer<Skills>(_owner);

        /// <summary>
        /// Sets <see cref="IsActivationPass"/>.
        /// </summary>
        /// <param name="isActivationPass">New value.</param>
        internal void SetActivationPass(bool isActivationPass)
        {
            _isActivationPass = isActivationPass;
        }

        /// <summary>
        /// Sets <see cref="IsPreviewQuery"/>.
        /// </summary>
        /// <param name="isPreviewQuery">New value.</param>
        internal void SetPreviewQuery(bool isPreviewQuery)
        {
            _isPreviewQuery = isPreviewQuery;
        }

        /// <summary>
        /// Prepares the context for processing a skill.
        /// </summary>
        /// <param name="frame">Quantum simulation frame.</param>
        /// <param name="owner">Entity that owns the skill.</param>
        /// <param name="config">Config of the skill.</param>
        /// <param name="skill">Pointer to the skill.</param>
        internal void Initialize(Frame frame, EntityRef owner, SkillConfig config, Skill* skill)
        {
            _frame            = frame;
            _owner            = owner;
            _config           = config;
            _skill            = skill;
            _timeScale        = FP._1;
            _isActivationPass = default;
            _isPreviewQuery   = default;

            InitializeUser();
        }

        /// <summary>
        /// Clears the context before it returns to the pool.
        /// </summary>
        internal void Reset()
        {
            ResetUser();

            _frame            = default;
            _owner            = default;
            _config           = default;
            _skill            = default;
            _timeScale        = FP._1;
            _isActivationPass = default;
            _isPreviewQuery   = default;
        }

        /// <summary>
        /// Partial method called at the end of <see cref="Initialize"/>, when the context is set up for a skill. Implement it to initialize custom members.
        /// </summary>
        partial void InitializeUser();

        /// <summary>
        /// Partial method called at the start of <see cref="Reset"/>, before the context is cleared and returns to the pool. Implement it to clear custom members.
        /// </summary>
        partial void ResetUser();
    }
}
