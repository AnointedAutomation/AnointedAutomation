// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>Who a cost-bucket reservation is for.</summary>
    public enum ShopifyBucketPriority
    {
        /// <summary>Not set. Rejected by the bucket.</summary>
        Unknown = 0,

        /// <summary>A person is waiting. Paced as if the outstanding background reservations were not there: only Shopify's
        /// reported budget and other interactive reservations make it wait. It still reserves, so later background
        /// callers queue behind it.</summary>
        Interactive = 1,

        /// <summary>No person is waiting (sweeps, syncs, jobs). Waits behind every reservation ahead of it. This is how
        /// every call behaved before priorities existed.</summary>
        Background = 2,
    }
}
