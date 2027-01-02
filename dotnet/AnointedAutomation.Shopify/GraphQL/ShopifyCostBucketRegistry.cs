// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Client-side model of Shopify's GraphQL cost bucket (leaky bucket: maximumAvailable points refilled at restoreRate
// per second, one bucket per app per shop). Every answer carries extensions.cost.throttleStatus; the bucket remembers
// it and, before the next call, says how long to wait until the bucket has refilled enough for that query's last
// requestedQueryCost. Each call reserves its cost on dispatch so concurrent callers queue behind each other instead of
// all firing into an empty bucket. Share one instance per shop.

using System;
using System.Collections.Concurrent;

namespace AnointedAutomation.Shopify.GraphQL
{

    /// <summary>One <see cref="ShopifyCostBucket"/> per shop domain (case-insensitive).</summary>
    public sealed class ShopifyCostBucketRegistry
    {
        private readonly ConcurrentDictionary<string, ShopifyCostBucket> _buckets =
            new ConcurrentDictionary<string, ShopifyCostBucket>(StringComparer.OrdinalIgnoreCase);

        /// <summary>How many shops have a bucket.</summary>
        public int Count => _buckets.Count;

        /// <summary>The bucket of one shop, created on first use.</summary>
        public ShopifyCostBucket For(string shopDomain)
        {
            if (string.IsNullOrWhiteSpace(shopDomain))
            {
                throw new ArgumentException("A shop domain is required.", nameof(shopDomain));
            }
            return _buckets.GetOrAdd(shopDomain.Trim(), _ => new ShopifyCostBucket());
        }
    }
}
