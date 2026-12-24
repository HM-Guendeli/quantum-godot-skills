namespace Quantum.Addons.Skills
{
    using System.Collections.Concurrent;
    using System.Collections.Generic;

    /// <summary>
    /// Pool of target lists used while searching for targets.
    /// </summary>
    public static partial class TargetListPool
    {
#if UNITY_6000_6_OR_NEWER
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
        private static ConcurrentBag<List<TargetRef>> _pool = new ConcurrentBag<List<TargetRef>>();

        /// <summary>
        /// Takes an empty list from the pool, or creates a new one if the pool is empty.
        /// </summary>
        /// <returns>Empty list taken from the pool.</returns>
        public static List<TargetRef> Get()
        {
            return _pool.TryTake(out List<TargetRef> list) ? list : new List<TargetRef>(4);
        }

        /// <summary>
        /// Clears the list and returns it to the pool.
        /// </summary>
        /// <param name="list">List to return.</param>
        public static void Return(List<TargetRef> list)
        {
            list.Clear();
            _pool.Add(list);
        }
    }
}
