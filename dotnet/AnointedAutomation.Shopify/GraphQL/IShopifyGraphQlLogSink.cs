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

    /// <summary>Receives every row the client would otherwise log itself.</summary>
    public interface IShopifyGraphQlLogSink
    {
        /// <summary>Handle one row.</summary>
        void Write(ShopifyGraphQlLogEvent logEvent);
    }
}
