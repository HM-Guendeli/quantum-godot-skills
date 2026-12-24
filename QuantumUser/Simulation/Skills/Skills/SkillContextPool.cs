namespace Quantum.Addons.Skills
{
    using System.Collections.Concurrent;

    /// <summary>
    /// Pool of <see cref="SkillContext"/> instances.
    /// </summary>
    internal static partial class SkillContextPool
    {
#if UNITY_6000_6_OR_NEWER
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
        private static ConcurrentBag<SkillContext> _pool = new ConcurrentBag<SkillContext>();

        /// <summary>
        /// Takes a context from the pool, or creates a new one if the pool is empty.
        /// </summary>
        /// <returns>Context taken from the pool.</returns>
        public static SkillContext Get()
        {
            return _pool.TryTake(out SkillContext context) ? context : new SkillContext();
        }

        /// <summary>
        /// Resets the context and returns it to the pool.
        /// </summary>
        /// <param name="context">Context to return.</param>
        public static void Return(SkillContext context)
        {
            context.Reset();
            _pool.Add(context);
        }
    }
}
