namespace Quantum.Addons.Skills
{
    using Quantum;

    /// <summary>
    /// Base class of attributes that mark fields drawn behind an enable toggle. Its drawer runs before the other property drawers of the field, for example the tooltip drawer.
    /// </summary>
    public abstract class ToggleableFieldsAttribute : PropertyAttribute
    {
        /// <summary>
        /// Creates the attribute.
        /// </summary>
        protected ToggleableFieldsAttribute()
        {
#if QUANTUM_UNITY
            order = -11000;
#endif
        }
    }
}
