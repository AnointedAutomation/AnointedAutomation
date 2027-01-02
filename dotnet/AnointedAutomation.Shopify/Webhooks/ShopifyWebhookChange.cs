// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Idempotent webhook subscription sync over the Admin GraphQL API. Lists every subscription, keeps the ones that
// already match a wanted (topic, uri), creates the missing ones, and deletes stale ones ONLY under the caller's own
// managed URI prefix (another app's or a hand-made subscription elsewhere is never touched). Re-running is safe:
// webhookSubscriptionCreate is unkeyed, so an unknown outcome is reported as a failure (never resent) and the next
// run's list shows whether it landed. Targets the 2026-10 schema (WebhookSubscription.uri).

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Shopify.GraphQL;
using AnointedAutomation.Logging;
using System.Linq;

namespace AnointedAutomation.Shopify.Webhooks
{

    /// <summary>What a sync did for one subscription.</summary>
    public enum ShopifyWebhookChange
    {
        /// <summary>Not set.</summary>
        Unknown = 0,
        /// <summary>Already present, left alone.</summary>
        Kept = 1,
        /// <summary>Created.</summary>
        Created = 2,
        /// <summary>Stale (under the managed prefix, not wanted), deleted.</summary>
        Deleted = 3,
        /// <summary>The create or delete failed; see Error.</summary>
        Failed = 4,
    }
}
