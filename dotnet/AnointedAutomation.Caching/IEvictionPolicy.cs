// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Caching
{
    /// <summary>
    /// A replaceable eviction policy that the cache notifies on add, access, update and remove, and that selects a
    /// victim when the cache is at capacity.
    /// </summary>
    /// <typeparam name="TKey">The cache key type. Must not be null.</typeparam>
    public interface IEvictionPolicy<TKey> where TKey : notnull
    {

        /// <summary>
        /// Clears all tracking state held by the policy.
        /// </summary>
        void Clear();

        /// <summary>
        /// Notifies the policy that a key was accessed (read or updated).
        /// </summary>
        /// <param name="key">The key that was accessed.</param>
        void OnAccessed(TKey key);
        /// <summary>
        /// Notifies the policy that a key was added to the cache.
        /// </summary>
        /// <param name="key">The key that was added.</param>
        void OnAdded(TKey key);

        /// <summary>
        /// Notifies the policy that a key was removed from the cache.
        /// </summary>
        /// <param name="key">The key that was removed.</param>
        void OnRemoved(TKey key);

        /// <summary>
        /// Selects the key that should be evicted next.
        /// </summary>
        /// <returns>The victim key.</returns>
        /// <exception cref="System.InvalidOperationException">The policy is empty and has no victim to select.</exception>
        TKey SelectVictim();
    }
}
