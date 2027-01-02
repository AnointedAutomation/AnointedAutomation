// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Pure retry decisions for Shopify Admin GraphQL: 429 (Retry-After), 5xx and network failures (backoff), and HTTP 200
// THROTTLED answers (wait what throttleStatus says the query needs). A 429 or a THROTTLED answer means Shopify did not
// run the document, so any request may be resent. A 5xx or a network failure leaves the outcome unknown: only a query
// or a mutation carrying an @idempotent key is resent; any other mutation is surfaced as Indeterminate, never retried.

using System;
using System.Net.Http.Headers;

namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>What to do after one attempt.</summary>
    public enum ShopifyRetryAction
    {
        /// <summary>Not set.</summary>
        Unknown = 0,

        /// <summary>Done: return the answer.</summary>
        Accept = 1,

        /// <summary>Wait <see cref="ShopifyRetryDecision.Delay"/> and send again.</summary>
        Retry = 2,

        /// <summary>Stop with <see cref="ShopifyCallOutcome.Failed"/>.</summary>
        GiveUp = 3,

        /// <summary>Stop with <see cref="ShopifyCallOutcome.Indeterminate"/> (unkeyed mutation, unknown outcome).</summary>
        StopIndeterminate = 4,
    }
}
