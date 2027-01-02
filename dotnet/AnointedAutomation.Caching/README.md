# AnointedAutomation.Caching

Jesus is King ✝️

An in-memory reference cache for .NET with no dependencies: an `ICache<TKey, TValue>` contract with absolute and
sliding expiration on an injected `TimeProvider`, a replaceable `IEvictionPolicy<TKey>`, and an LRU policy with
capacity enforcement.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Caching.svg)](https://www.nuget.org/packages/AnointedAutomation.Caching) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Caching.svg)](https://www.nuget.org/packages/AnointedAutomation.Caching)

## Installation

```bash
dotnet add package AnointedAutomation.Caching
```

- Target framework: `net10.0`
- Dependencies: none

## Public contract

`ICache<TKey, TValue>` exposes `TryGet`, `Set`, `Remove`, `Clear` and `Count`. A cached `null` or `default` is a hit:
`TryGet` returns `true` and reports the value, so misses are distinguishable from cached defaults.

`CacheEntryOptions(TimeSpan? absoluteExpirationRelativeToNow, TimeSpan? slidingExpiration)` takes both values
explicitly; both null means no expiration (lives until evicted or removed). Each value, when set, must be greater than
`TimeSpan.Zero`.

`MemoryCache<TKey, TValue>(int capacity, IEvictionPolicy<TKey> evictionPolicy, TimeProvider timeProvider)` is the
in-memory implementation. `Capacity` is fixed after construction and must be at least 1.

## Expiration

An entry expires when `now >= expiresAt`, so the exact boundary counts as expired. The effective deadline is the earlier
of the absolute deadline and the sliding deadline when both are set. An expired entry found by any read is removed and
reported as a miss; it is never revived. A sliding deadline moves to `now + sliding` on every hit, capped at the
absolute deadline when both are set. Expiry is lazy: it is checked on read and on insert, with no background timer.

## Eviction

`IEvictionPolicy<TKey>` is called on add, access, update and remove. `LruEvictionPolicy<TKey>` uses a `LinkedList<TKey>`
plus a `Dictionary<TKey, LinkedListNode<TKey>>`, so every operation is O(1). `SelectVictim` on an empty policy throws
`InvalidOperationException`. When `Count == capacity` and a new key is set, the cache first removes expired entries, then
asks the policy for one victim.

## Thread safety

One private lock object guards the dictionary and the policy. Capacity must be at least 1. The cache holds at most
`capacity` entries plus one linked list node each; no background timer runs.

## Failure behavior

Every exception type and when it is thrown:

- `ArgumentOutOfRangeException` naming `capacity` when capacity is less than 1.
- `ArgumentNullException` naming `evictionPolicy` or `timeProvider` when either is null.
- `ArgumentNullException` naming `options` when `Set` is called with null options.
- `ArgumentOutOfRangeException` naming `absoluteExpirationRelativeToNow` or `slidingExpiration` when a set value is not
  greater than `TimeSpan.Zero`.
- `InvalidOperationException` from `LruEvictionPolicy<TKey>.SelectVictim` when the policy is empty.

## Usage example

```csharp
using AnointedAutomation.Caching;

ICache<string, string> cache = new MemoryCache<string, string>(
    100,
    new LruEvictionPolicy<string>(),
    TimeProvider.System);

cache.Set("key", "value", new CacheEntryOptions(TimeSpan.FromSeconds(30), null));
bool got = cache.TryGet("key", out string? value); // true, value == "value"
cache.Remove("key");
cache.Clear();
```

## Related packages

None. The package has no NuGet or AnointedAutomation dependency.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
