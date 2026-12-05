// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Hook that lets the consumer veto a resend the retry policy would otherwise make. A consumer that moves money (capture,
// void) can refuse to resend those mutations even when they carry an @idempotent key. The guard can only restrict: it is
// asked only when the policy already decided to resend, so it can never allow what the policy forbids.

namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>Why the client is about to send the same request again.</summary>
    public enum ShopifyResendReason
    {
        /// <summary>Not set.</summary>
        Unknown = 0,

        /// <summary>HTTP 429: Shopify did not run the document.</summary>
        RateLimited = 1,

        /// <summary>HTTP 200 THROTTLED: Shopify did not run the document.</summary>
        Throttled = 2,

        /// <summary>A 5xx or a network failure: the document may have run. Only a query or a keyed mutation reaches here.</summary>
        UnknownOutcome = 3,
    }

    /// <summary>Consumer veto over resends.</summary>
    public interface IShopifyResendGuard
    {
        /// <summary>Return false to refuse the resend. A refused resend after
        /// <see cref="ShopifyResendReason.UnknownOutcome"/> of a mutation ends as <see cref="ShopifyCallOutcome.Indeterminate"/>
        /// (it may have applied; reconcile before acting again); any other refused resend ends as
        /// <see cref="ShopifyCallOutcome.Failed"/>.</summary>
        bool MayResend(ShopifyGraphQlRequest request, ShopifyResendReason reason);
    }
}
