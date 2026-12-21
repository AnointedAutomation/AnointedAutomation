// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Delegated logging. By default the client writes its own rows through AnointedAutomation.Logging. A consumer that keeps
// one central, gated log line sets ShopifyGraphQlClientOptions.LogSink: the client then writes nothing itself and hands
// every row to the sink, which decides whether and how to log it. No row ever carries the access token.

using System;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>What a client log row is about.</summary>
    public enum ShopifyGraphQlLogKind
    {
        /// <summary>Not set.</summary>
        Unknown = 0,

        /// <summary>The HTTP call failed without an answer (Warning).</summary>
        NetworkFailure = 1,

        /// <summary>The HTTP call timed out (Warning).</summary>
        Timeout = 2,

        /// <summary>An answer whose body is not JSON (Warning).</summary>
        NonJsonBody = 3,

        /// <summary>A 2xx answer whose body is not JSON; the call failed (Error).</summary>
        NonJsonAnswer = 4,

        /// <summary>The call will be sent again (Warning).</summary>
        Retry = 5,

        /// <summary>A mutation met a 5xx or network failure and was not resent: it may have applied (Critical).</summary>
        IndeterminateOutcome = 6,

        /// <summary>The client stopped after a final answer that is not a success, THROTTLED included (Error).</summary>
        GaveUp = 7,

        /// <summary>A query answered with errors and data (Warning).</summary>
        PartialData = 8,

        /// <summary>A query answered with errors and no data (Error).</summary>
        QueryFailed = 9,

        /// <summary>A mutation answered with errors, userErrors or no payload (Error).</summary>
        MutationNotApplied = 10,

        /// <summary>The call was not sent: the cost bucket needs longer than the request's wait budget (Warning).</summary>
        NotSent = 11,
    }

    /// <summary>One client log row.</summary>
    /// <param name="Kind">What the row is about.</param>
    /// <param name="Level">The level the client logs it at when it logs itself.</param>
    /// <param name="Operation">The GraphQL operation name.</param>
    /// <param name="StatusCode">The last HTTP status, 0 when no answer arrived.</param>
    /// <param name="Message">The full text the client would log, body snippet included.</param>
    /// <param name="BodySnippet">At most <see cref="ShopifyGraphQlClient.LogSnippetLength"/> characters of the body, or null.</param>
    /// <param name="Exception">The exception behind the row, or null.</param>
    public sealed record ShopifyGraphQlLogEvent(ShopifyGraphQlLogKind Kind, MessageType Level, string Operation, int StatusCode,
        string Message, string? BodySnippet, Exception? Exception);

    /// <summary>Receives every row the client would otherwise log itself.</summary>
    public interface IShopifyGraphQlLogSink
    {
        /// <summary>Handle one row.</summary>
        void Write(ShopifyGraphQlLogEvent logEvent);
    }
}
