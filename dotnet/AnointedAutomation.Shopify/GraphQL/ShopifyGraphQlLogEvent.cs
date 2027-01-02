// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Delegated logging. By default the client writes its own rows through AnointedAutomation.Logging. A consumer that keeps
// one central, gated log line sets ShopifyGraphQlClientOptions.LogSink: the client then writes nothing itself and hands
// every row to the sink, which decides whether and how to log it. No row ever carries the access token.

using System;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Shopify.GraphQL
{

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
}
