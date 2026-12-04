// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// What ShopifyGraphQlClient.SendFinalAsync returns for any final answer instead of throwing: the status and the raw body
// (4xx and 5xx included), how the call ended, and the parsed envelope when the body is JSON.

using System;

namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>The final state of one send, whatever Shopify answered.</summary>
    public sealed class ShopifyGraphQlFinalResult
    {
        /// <summary>Create a result.</summary>
        public ShopifyGraphQlFinalResult(ShopifyCallOutcome outcome, int statusCode, string? body, ShopifyGraphQlResponse? response,
            string? reason, bool throttled, Exception? error, int attempts, DateTimeOffset? retryNotBefore)
        {
            Outcome = outcome;
            StatusCode = statusCode;
            Body = body;
            Response = response;
            Reason = reason;
            Throttled = throttled;
            Error = error;
            Attempts = attempts;
            RetryNotBefore = retryNotBefore;
        }

        /// <summary><see cref="ShopifyCallOutcome.Answered"/> for a 2xx answer that is not THROTTLED (it may still carry
        /// top-level errors); <see cref="ShopifyCallOutcome.Failed"/> for a final answer that is not a success;
        /// <see cref="ShopifyCallOutcome.Indeterminate"/> for a mutation that may have applied and was not resent;
        /// <see cref="ShopifyCallOutcome.NotSent"/> when the wait budget stopped the next send.</summary>
        public ShopifyCallOutcome Outcome { get; }

        /// <summary>The last HTTP status, 0 when no answer arrived (network failure, or not sent on the first round).</summary>
        public int StatusCode { get; }

        /// <summary>The raw body of the last answer, or null when there was none.</summary>
        public string? Body { get; }

        /// <summary>The parsed envelope of the last answer, or null when there was none or its body is not JSON.</summary>
        public ShopifyGraphQlResponse? Response { get; }

        /// <summary>Why the call did not succeed (error messages and codes only), or null for an answered call.</summary>
        public string? Reason { get; }

        /// <summary>True when the last answer was a 2xx THROTTLED answer (retry rounds ran out).</summary>
        public bool Throttled { get; }

        /// <summary>The network or parse exception behind the end of the call, or null.</summary>
        public Exception? Error { get; }

        /// <summary>HTTP sends made (rounds not sent because of the wait budget are not counted).</summary>
        public int Attempts { get; }

        /// <summary>For <see cref="ShopifyCallOutcome.NotSent"/>: when the bucket model expects the cost to be payable.</summary>
        public DateTimeOffset? RetryNotBefore { get; }
    }
}
