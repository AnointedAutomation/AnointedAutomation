// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Caching
{
    /// <summary>
    /// The contract for a cache that distinguishes a missing entry from a cached default or null value.
    /// </summary>
    /// <typeparam name="TKey">The cache key type. Must not be null.</typeparam>
    /// <typeparam name="TValue">The cached value type.</typeparam>
    public interface ICache<in TKey, TValue> where TKey : notnull
    {

        /// <summary>
        /// Gets the number of entries currently in the cache.
        /// </summary>
        int Count { get; }

        /// <summary>
        /// Removes all entries from the cache and resets the eviction policy.
        /// </summary>
        void Clear();

        /// <summary>
        /// Removes the entry for a key, if present.
        /// </summary>
        /// <param name="key">The key to remove.</param>
        /// <returns>True when an entry was removed; false when the key was absent.</returns>
        bool Remove(TKey key);

        /// <summary>
        /// Stores a value under a key with the given expiration options, replacing any existing entry for the same key.
        /// When the cache is at capacity and the key is new, expired entries are removed first and then one victim is
        /// selected by the eviction policy.
        /// </summary>
        /// <param name="key">The key to store.</param>
        /// <param name="value">The value to store.</param>
        /// <param name="options">The expiration options for the entry.</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="options"/> is null.</exception>
        void Set(TKey key, TValue value, CacheEntryOptions options);
        /// <summary>
        /// Tries to read a value from the cache. Returns true and sets <paramref name="value"/> when the key is present
        /// and not expired, including when the cached value is null or default. Returns false when the key is missing or
        /// expired; an expired entry is removed and is never revived.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <param name="value">The cached value, or the default of <typeparamref name="TValue"/> when the result is false.</param>
        /// <returns>True when a non-expired value was found; otherwise false.</returns>
        bool TryGet(TKey key, out TValue value);
    }
}
