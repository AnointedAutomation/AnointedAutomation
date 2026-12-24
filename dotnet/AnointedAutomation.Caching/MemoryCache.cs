// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Caching
{
    /// <summary>
    /// An in-memory reference cache behind an <see cref="ICache{TKey, TValue}"/> contract. Expiration is absolute and
    /// sliding on an injected <see cref="TimeProvider"/>, eviction uses a replaceable <see cref="IEvictionPolicy{TKey}"/>,
    /// and the capacity is hard-enbounded. All mutable state is guarded by one private lock.
    /// </summary>
    /// <typeparam name="TKey">The cache key type. Must not be null.</typeparam>
    /// <typeparam name="TValue">The cached value type.</typeparam>
    public sealed class MemoryCache<TKey, TValue> : ICache<TKey, TValue> where TKey : notnull
    {
        private readonly int _capacity;
        private readonly Dictionary<TKey, Entry> _entries;
        private readonly object _lock = new object();
        private readonly IEvictionPolicy<TKey> _policy;
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Creates the cache and validates every input up front.
        /// </summary>
        /// <param name="capacity">The maximum number of entries. Must be at least 1.</param>
        /// <param name="evictionPolicy">The eviction policy used when the cache is at capacity.</param>
        /// <param name="timeProvider">The clock used to compute and check expiration.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is less than 1.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="evictionPolicy"/> or <paramref name="timeProvider"/> is null.</exception>
        public MemoryCache(int capacity, IEvictionPolicy<TKey> evictionPolicy, TimeProvider timeProvider)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(capacity),
                    capacity,
                    "Capacity must be at least 1.");
            }

            if (evictionPolicy == null)
            {
                throw new ArgumentNullException(nameof(evictionPolicy));
            }

            if (timeProvider == null)
            {
                throw new ArgumentNullException(nameof(timeProvider));
            }

            _capacity = capacity;
            _policy = evictionPolicy;
            _timeProvider = timeProvider;
            _entries = new Dictionary<TKey, Entry>();
        }

        /// <summary>
        /// Gets the maximum number of entries the cache can hold.
        /// </summary>
        public int Capacity
        {
            get
            {
                return _capacity;
            }
        }

        /// <summary>
        /// Gets the number of entries currently in the cache.
        /// </summary>
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _entries.Count;
                }
            }
        }

        /// <summary>
        /// Removes all entries from the cache and resets the eviction policy.
        /// </summary>
        public void Clear()
        {
            lock (_lock)
            {
                List<TKey> keys = new List<TKey>(_entries.Keys);
                foreach (TKey key in keys)
                {
                    _policy.OnRemoved(key);
                }

                _entries.Clear();
                _policy.Clear();
            }
        }

        /// <summary>
        /// Removes the entry for a key, if present, and notifies the eviction policy.
        /// </summary>
        /// <param name="key">The key to remove.</param>
        /// <returns>True when an entry was removed; false when the key was absent.</returns>
        public bool Remove(TKey key)
        {
            lock (_lock)
            {
                if (_entries.Remove(key, out _))
                {
                    _policy.OnRemoved(key);
                    return true;
                }

                return false;
            }
        }

        /// <summary>
        /// Stores a value under a key with the given expiration options, replacing any existing entry for the same key.
        /// When the cache is at capacity and the key is new, expired entries are removed first and then one victim is
        /// selected by the eviction policy.
        /// </summary>
        /// <param name="key">The key to store.</param>
        /// <param name="value">The value to store.</param>
        /// <param name="options">The expiration options for the entry.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public void Set(TKey key, TValue value, CacheEntryOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            lock (_lock)
            {
                DateTimeOffset now = _timeProvider.GetUtcNow();

                DateTimeOffset? absoluteDeadline = ComputeAbsoluteDeadline(options, now);
                TimeSpan? slidingSpan = options.SlidingExpiration;
                DateTimeOffset? slidingDeadline = ComputeSlidingDeadline(options, now, absoluteDeadline);

                if (_entries.TryGetValue(key, out Entry? existing))
                {
                    UpdateExisting(key, existing, value, absoluteDeadline, slidingSpan, slidingDeadline);
                    return;
                }

                FreeCapacity(now);

                Entry entry = new Entry
                {
                    Value = value,
                    AbsoluteDeadline = absoluteDeadline,
                    SlidingSpan = slidingSpan,
                    SlidingDeadline = slidingDeadline
                };
                _entries[key] = entry;
                _policy.OnAdded(key);
            }
        }

        /// <summary>
        /// Tries to read a value from the cache. Returns true and sets <paramref name="value"/> when the key is present
        /// and not expired, including when the cached value is null or default. Returns false when the key is missing or
        /// expired; an expired entry is removed and is never revived. A sliding deadline, when set, moves to now plus the
        /// sliding span on every hit, capped at the absolute deadline when both are set.
        /// </summary>
        /// <param name="key">The key to read.</param>
        /// <param name="value">The cached value, or the default of <typeparamref name="TValue"/> when the result is false.</param>
        /// <returns>True when a non-expired value was found; otherwise false.</returns>
        public bool TryGet(TKey key, out TValue value)
        {
            lock (_lock)
            {
                DateTimeOffset now = _timeProvider.GetUtcNow();

                if (!_entries.TryGetValue(key, out Entry? entry))
                {
                    value = default!;
                    return false;
                }

                if (IsExpired(entry, now))
                {
                    _entries.Remove(key);
                    _policy.OnRemoved(key);
                    value = default!;
                    return false;
                }

                if (entry.SlidingDeadline.HasValue)
                {
                    DateTimeOffset newSliding = now + entry.SlidingSpan!.Value;
                    if (entry.AbsoluteDeadline.HasValue && newSliding > entry.AbsoluteDeadline.Value)
                    {
                        newSliding = entry.AbsoluteDeadline.Value;
                    }

                    entry.SlidingDeadline = newSliding;
                }

                _policy.OnAccessed(key);
                value = entry.Value;
                return true;
            }
        }

        /// <summary>
        /// Computes the absolute deadline for an entry, or null when it has no absolute expiration.
        /// </summary>
        /// <param name="options">The expiration options for the entry.</param>
        /// <param name="now">The current time from the injected clock.</param>
        /// <returns>The absolute deadline, or null.</returns>
        private static DateTimeOffset? ComputeAbsoluteDeadline(CacheEntryOptions options, DateTimeOffset now)
        {
            return options.AbsoluteExpirationRelativeToNow.HasValue
                ? now + options.AbsoluteExpirationRelativeToNow.Value
                : null;
        }

        /// <summary>
        /// Computes the sliding deadline for an entry, capped at the absolute deadline when both are set.
        /// </summary>
        /// <param name="options">The expiration options for the entry.</param>
        /// <param name="now">The current time from the injected clock.</param>
        /// <param name="absoluteDeadline">The absolute deadline, or null.</param>
        /// <returns>The sliding deadline, or null when there is no sliding expiration.</returns>
        private static DateTimeOffset? ComputeSlidingDeadline(
            CacheEntryOptions options,
            DateTimeOffset now,
            DateTimeOffset? absoluteDeadline)
        {
            if (!options.SlidingExpiration.HasValue)
            {
                return null;
            }

            DateTimeOffset deadline = now + options.SlidingExpiration.Value;
            return absoluteDeadline.HasValue && deadline > absoluteDeadline.Value
                ? absoluteDeadline.Value
                : deadline;
        }

        /// <summary>
        /// Removes expired entries, and then one victim through the eviction policy, when the cache is at capacity.
        /// </summary>
        /// <param name="now">The current time from the injected clock.</param>
        private void FreeCapacity(DateTimeOffset now)
        {
            if (_entries.Count != _capacity)
            {
                return;
            }

            List<TKey> expired = _entries
                .Where(pair => IsExpired(pair.Value, now))
                .Select(pair => pair.Key)
                .ToList();

            foreach (TKey expiredKey in expired)
            {
                _entries.Remove(expiredKey);
                _policy.OnRemoved(expiredKey);
            }

            if (_entries.Count == _capacity)
            {
                TKey victim = _policy.SelectVictim();
                _entries.Remove(victim);
                _policy.OnRemoved(victim);
            }
        }

        /// <summary>
        /// Tells whether an entry has expired at a point in time. An entry expires when now is at or past its effective
        /// deadline, which is the earlier of the absolute deadline and the sliding deadline when both are set.
        /// </summary>
        /// <param name="entry">The entry to check.</param>
        /// <param name="now">The current time from the injected clock.</param>
        /// <returns>True when the entry is expired at <paramref name="now"/>; otherwise false.</returns>
        private static bool IsExpired(Entry entry, DateTimeOffset now)
        {
            DateTimeOffset? expiresAt = entry.AbsoluteDeadline;

            if (entry.SlidingDeadline.HasValue)
            {
                if (expiresAt.HasValue)
                {
                    expiresAt = entry.SlidingDeadline.Value < expiresAt.Value
                        ? entry.SlidingDeadline.Value
                        : expiresAt.Value;
                }
                else
                {
                    expiresAt = entry.SlidingDeadline.Value;
                }
            }

            return expiresAt.HasValue && now >= expiresAt.Value;
        }

        /// <summary>
        /// Replaces the value and expiration state of an existing entry and marks it as accessed.
        /// </summary>
        /// <param name="key">The key of the existing entry.</param>
        /// <param name="existing">The entry to update.</param>
        /// <param name="value">The new value.</param>
        /// <param name="absoluteDeadline">The new absolute deadline, or null.</param>
        /// <param name="slidingSpan">The new sliding span, or null.</param>
        /// <param name="slidingDeadline">The new sliding deadline, or null.</param>
        private void UpdateExisting(
            TKey key,
            Entry existing,
            TValue value,
            DateTimeOffset? absoluteDeadline,
            TimeSpan? slidingSpan,
            DateTimeOffset? slidingDeadline)
        {
            existing.Value = value;
            existing.AbsoluteDeadline = absoluteDeadline;
            existing.SlidingSpan = slidingSpan;
            existing.SlidingDeadline = slidingDeadline;
            _policy.OnAccessed(key);
        }

        /// <summary>
        /// One cached entry: its value, its absolute deadline, its sliding span and its current sliding deadline.
        /// </summary>
        private sealed class Entry
        {
            public DateTimeOffset? AbsoluteDeadline { get; set; }
            public DateTimeOffset? SlidingDeadline { get; set; }
            public TimeSpan? SlidingSpan { get; set; }
            public TValue Value { get; set; } = default!;
        }
    }
}
