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
        public ShopifyGraphQlFinalResult(ShopifyCallOutcome outcome,
            (int StatusCode, string? Body, ShopifyGraphQlResponse? Response) answer,
            string? reason, bool throttled, Exception? error, int attempts, DateTimeOffset? retryNotBefore)
        {
            Outcome = outcome;
            StatusCode = answer.StatusCode;
            Body = answer.Body;
            Response = answer.Response;
            Reason = reason;
            Throttled = throttled;
            Error = error;
            Attempts = attempts;
            RetryNotBefore = retryNotBefore;
        }

        /// <summary>HTTP sends made (rounds not sent because of the wait budget are not counted).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public int Attempts { get; }

        /// <summary>The raw body of the last answer, or null when there was none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Body { get; }

        /// <summary>The network or parse exception behind the end of the call, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public Exception? Error { get; }

        /// <summary><see cref="ShopifyCallOutcome.Answered"/> for a 2xx answer that is not THROTTLED (it may still carry
        /// top-level errors); <see cref="ShopifyCallOutcome.Failed"/> for a final answer that is not a success;
        /// <see cref="ShopifyCallOutcome.Indeterminate"/> for a mutation that may have applied and was not resent;
        /// <see cref="ShopifyCallOutcome.NotSent"/> when the wait budget stopped the next send.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ShopifyCallOutcome Outcome { get; }

        /// <summary>Why the call did not succeed (error messages and codes only), or null for an answered call.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? Reason { get; }

        /// <summary>The parsed envelope of the last answer, or null when there was none or its body is not JSON.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public ShopifyGraphQlResponse? Response { get; }

        /// <summary>For <see cref="ShopifyCallOutcome.NotSent"/>: when the bucket model expects the cost to be payable.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public DateTimeOffset? RetryNotBefore { get; }

        /// <summary>The last HTTP status, 0 when no answer arrived (network failure, or not sent on the first round).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int StatusCode { get; }

        /// <summary>True when the last answer was a 2xx THROTTLED answer (retry rounds ran out).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool Throttled { get; }
    }
}
