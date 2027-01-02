// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{

    /// <summary>Fetches and caches an agent's key directory. Injected so tests and hosts can replace transport and caching.</summary>
    public interface IWebBotAuthKeyDirectoryClient
    {
        /// <summary>Gets the key set for an agent origin.</summary>
        /// <param name="agent">The agent origin named by Signature-Agent.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The key set, or null when the agent publishes none.</returns>
        Task<WebBotAuthKeySet?> GetAsync(string agent, CancellationToken cancellationToken);
    }
}
