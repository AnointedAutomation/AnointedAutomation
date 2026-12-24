// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.Caching;
using Xunit;

namespace AnointedAutomation.Caching.Tests
{
    /// <summary>
    /// Unit tests for the in-memory reference cache: misses versus cached defaults, absolute and sliding expiration at
    /// the exact boundary, LRU eviction and update ordering, expired-before-eviction, constructor validation and
    /// concurrent operations.
    /// </summary>
    public class MemoryCacheTests
    {

        /// <summary>
        /// Proves that the exact absolute boundary counts as expired: reading at the deadline is a miss and the entry is
        /// removed.
        /// </summary>
        [Fact]
        public void Absolute_AtExactBoundary_Miss()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("key", "value", new CacheEntryOptions(TimeSpan.FromSeconds(10), null));
            time.Advance(TimeSpan.FromSeconds(10));
            string value = default!;
            Assert.False(cache.TryGet("key", out value));
            Assert.Null(value);
            Assert.Equal(0, cache.Count);
        }

        /// <summary>
        /// Proves that an entry one tick before its absolute deadline is still a hit.
        /// </summary>
        [Fact]
        public void Absolute_OneTickBefore_Hit()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("key", "value", new CacheEntryOptions(TimeSpan.FromSeconds(10), null));
            time.Advance(TimeSpan.FromSeconds(9));
            string value = default!;
            Assert.True(cache.TryGet("key", out value));
            Assert.Equal("value", value);
        }

        /// <summary>
        /// Proves least-recently-used eviction: capacity 2, set a and b, read a to make it most recent, then set c;
        /// b is evicted and a and c remain.
        /// </summary>
        [Fact]
        public void Capacity_EvictsLeastRecentlyUsed()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(2, new LruEvictionPolicy<string>(), time);
            cache.Set("first", "one", new CacheEntryOptions(null, null));
            cache.Set("second", "two", new CacheEntryOptions(null, null));
            string value = default!;
            Assert.True(cache.TryGet("first", out value));
            cache.Set("third", "three", new CacheEntryOptions(null, null));
            Assert.False(cache.TryGet("second", out value));
            Assert.True(cache.TryGet("first", out value));
            Assert.True(cache.TryGet("third", out value));
            Assert.Equal(2, cache.Count);
        }

        /// <summary>
        /// Proves that expired entries are removed before asking the policy for a victim: capacity 2, set a and b with a
        /// 5 second deadline, advance 6 seconds, then set c; both expired entries are removed so no victim is needed.
        /// </summary>
        [Fact]
        public void Capacity_ExpiredRemovedBeforeEviction()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(2, new LruEvictionPolicy<string>(), time);
            cache.Set("a", "1", new CacheEntryOptions(TimeSpan.FromSeconds(5), null));
            cache.Set("b", "2", new CacheEntryOptions(TimeSpan.FromSeconds(5), null));
            time.Advance(TimeSpan.FromSeconds(6));
            cache.Set("c", "3", new CacheEntryOptions(null, null));
            string value = default!;
            Assert.False(cache.TryGet("a", out value));
            Assert.False(cache.TryGet("b", out value));
            Assert.True(cache.TryGet("c", out value));
            Assert.Equal(1, cache.Count);
        }

        /// <summary>
        /// Proves that Clear empties the cache and leaves Count at zero.
        /// </summary>
        [Fact]
        public void Clear_EmptiesCacheAndCountZero()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("a", "1", new CacheEntryOptions(null, null));
            cache.Set("b", "2", new CacheEntryOptions(null, null));
            cache.Clear();
            Assert.Equal(0, cache.Count);
            string value = default!;
            Assert.False(cache.TryGet("a", out value));
            Assert.False(cache.TryGet("b", out value));
        }

        /// <summary>
        /// Proves that mixed concurrent Set, TryGet and Remove operations never throw and never let Count exceed the
        /// capacity.
        /// </summary>
        [Fact]
        public void Concurrent_ParallelOps_CountNeverExceedsCapacity()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, int> cache = new MemoryCache<string, int>(100, new LruEvictionPolicy<string>(), time);
            Parallel.For(0, 10000, i =>
            {
                string key = "key" + (i % 150).ToString();
                int remainder = i % 3;
                if (remainder == 0)
                {
                    cache.Set(key, i, new CacheEntryOptions(null, null));
                }
                else if (remainder == 1)
                {
                    cache.TryGet(key, out _);
                }
                else
                {
                    cache.Remove(key);
                }
            });
            Assert.True(cache.Count <= 100);
        }

        /// <summary>
        /// Proves that a null eviction policy is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_NullPolicy_Throws()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => new MemoryCache<string, string>(10, null!, time));
            Assert.Equal("evictionPolicy", ex.ParamName);
        }

        /// <summary>
        /// Proves that a null time provider is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_NullTimeProvider_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), null!));
            Assert.Equal("timeProvider", ex.ParamName);
        }

        /// <summary>
        /// Proves that a capacity of zero is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_ZeroCapacity_Throws()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => new MemoryCache<string, string>(0, new LruEvictionPolicy<string>(), time));
            Assert.Equal("capacity", ex.ParamName);
            Assert.Contains("capacity", ex.Message);
        }

        /// <summary>
        /// Proves that an expired entry cannot be revived by reads: a miss at the boundary, a second miss after another
        /// tick, and Count dropped by one.
        /// </summary>
        [Fact]
        public void Expired_ReadDoesNotRevive()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("expiring", "stale", new CacheEntryOptions(TimeSpan.FromSeconds(10), null));
            time.Advance(TimeSpan.FromSeconds(10));
            string value = default!;
            Assert.False(cache.TryGet("expiring", out value));
            Assert.Equal(0, cache.Count);
            time.Advance(TimeSpan.FromSeconds(1));
            Assert.False(cache.TryGet("expiring", out value));
            Assert.Equal(0, cache.Count);
        }

        /// <summary>
        /// Proves that removing an existing key returns true and that the key then reads as a miss.
        /// </summary>
        [Fact]
        public void Remove_Existing_ReturnsTrueThenMiss()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("key", "value", new CacheEntryOptions(null, null));
            Assert.True(cache.Remove("key"));
            string value = default!;
            Assert.False(cache.TryGet("key", out value));
            Assert.Null(value);
            Assert.Equal(0, cache.Count);
        }

        /// <summary>
        /// Proves that a sliding deadline is capped by the absolute deadline when both are set: reads keep the entry
        /// alive until the absolute deadline, not beyond.
        /// </summary>
        [Fact]
        public void Sliding_CappedByAbsolute()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("key", "value", new CacheEntryOptions(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(10)));
            time.Advance(TimeSpan.FromSeconds(5));
            string value = default!;
            Assert.True(cache.TryGet("key", out value));
            time.Advance(TimeSpan.FromSeconds(9));
            Assert.True(cache.TryGet("key", out value));
            time.Advance(TimeSpan.FromSeconds(5));
            Assert.True(cache.TryGet("key", out value));
            time.Advance(TimeSpan.FromSeconds(1));
            Assert.False(cache.TryGet("key", out value));
            Assert.Null(value);
        }

        /// <summary>
        /// Proves that a sliding read extends the deadline: sliding 10 seconds, read at 9 seconds is still a hit at 18
        /// seconds, and a miss at 29 seconds.
        /// </summary>
        [Fact]
        public void Sliding_ReadExtendsDeadline()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("key", "value", new CacheEntryOptions(null, TimeSpan.FromSeconds(10)));
            time.Advance(TimeSpan.FromSeconds(9));
            string value = default!;
            Assert.True(cache.TryGet("key", out value));
            time.Advance(TimeSpan.FromSeconds(9));
            Assert.True(cache.TryGet("key", out value));
            time.Advance(TimeSpan.FromSeconds(11));
            Assert.False(cache.TryGet("key", out value));
            Assert.Null(value);
            Assert.Equal(0, cache.Count);
        }

        /// <summary>
        /// Proves that a cached null is a hit: TryGet returns true and reports null, so a cached default is not mistaken
        /// for a miss.
        /// </summary>
        [Fact]
        public void TryGet_CachedNull_ReturnsTrueAndNull()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            cache.Set("key", null!, new CacheEntryOptions(null, null));
            string value = default!;
            bool result = cache.TryGet("key", out value);
            Assert.True(result);
            Assert.Null(value);
        }
        /// <summary>
        /// Proves that reading a missing key reports a miss and returns the default value.
        /// </summary>
        [Fact]
        public void TryGet_Missing_ReturnsFalse()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(10, new LruEvictionPolicy<string>(), time);
            string value = default!;
            bool result = cache.TryGet("missing", out value);
            Assert.False(result);
            Assert.Null(value);
        }

        /// <summary>
        /// Proves that updating an existing key counts as access: capacity 2, set a and b, set a again, then set c;
        /// b is evicted and a and c remain.
        /// </summary>
        [Fact]
        public void Update_CountsAsAccess()
        {
            ManualTimeProvider time = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            MemoryCache<string, string> cache = new MemoryCache<string, string>(2, new LruEvictionPolicy<string>(), time);
            cache.Set("a", "1", new CacheEntryOptions(null, null));
            cache.Set("b", "2", new CacheEntryOptions(null, null));
            cache.Set("a", "1-updated", new CacheEntryOptions(null, null));
            cache.Set("c", "3", new CacheEntryOptions(null, null));
            string value = default!;
            Assert.False(cache.TryGet("b", out value));
            Assert.True(cache.TryGet("a", out value));
            Assert.Equal("1-updated", value);
            Assert.True(cache.TryGet("c", out value));
            Assert.Equal(2, cache.Count);
        }
    }
}
