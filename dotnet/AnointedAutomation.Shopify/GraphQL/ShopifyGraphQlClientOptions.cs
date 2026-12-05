// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>Collaborators of <see cref="ShopifyGraphQlClient"/>. Every property is required (validated by the client).</summary>
    public sealed class ShopifyGraphQlClientOptions
    {
        /// <summary>Retry limits and backoff.</summary>
        public required ShopifyRetryPolicy RetryPolicy { get; init; }

        /// <summary>The shop's cost bucket (share one per shop, see <see cref="ShopifyCostBucketRegistry"/>).</summary>
        public required ShopifyCostBucket CostBucket { get; init; }

        /// <summary>Hook awaited around each send.</summary>
        public required IShopifyRequestScheduler Scheduler { get; init; }

        /// <summary>How the client waits (Task.Delay in production, a recorder in tests).</summary>
        public required Func<TimeSpan, CancellationToken, Task> Delay { get; init; }

        /// <summary>Clock for the cost bucket and Retry-After dates.</summary>
        public required TimeProvider Clock { get; init; }

        /// <summary>Cap on one pre-throttle wait.</summary>
        public required TimeSpan MaxPreThrottleWait { get; init; }

        /// <summary>Optional veto over resends (see <see cref="IShopifyResendGuard"/>). Null: every resend the retry policy
        /// allows is made.</summary>
        public IShopifyResendGuard? ResendGuard { get; init; }

        /// <summary>Optional sink for every row the client would log itself (see <see cref="IShopifyGraphQlLogSink"/>). Null:
        /// the client logs through <c>AnointedAutomation.Logging</c>. When set, the client writes no log row of its own.</summary>
        public IShopifyGraphQlLogSink? LogSink { get; init; }

        /// <summary>Standard collaborators: <see cref="ShopifyRetryPolicy.Default"/>, the given bucket, immediate
        /// scheduling, Task.Delay, the system clock and a 30 s pre-throttle cap.</summary>
        public static ShopifyGraphQlClientOptions Standard(ShopifyCostBucket costBucket) => new ShopifyGraphQlClientOptions
        {
            RetryPolicy = ShopifyRetryPolicy.Default,
            CostBucket = costBucket ?? throw new ArgumentNullException(nameof(costBucket)),
            Scheduler = ImmediateShopifyRequestScheduler.Instance,
            Delay = (wait, token) => Task.Delay(wait, token),
            Clock = TimeProvider.System,
            MaxPreThrottleWait = TimeSpan.FromSeconds(30),
        };
    }
}
