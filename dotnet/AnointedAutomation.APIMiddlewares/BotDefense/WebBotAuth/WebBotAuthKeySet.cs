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

    /// <summary>An agent's published key set, with the agent origin it was fetched from.</summary>
    public sealed class WebBotAuthKeySet
    {
        /// <summary>Creates a key set.</summary>
        /// <param name="agent">The agent origin.</param>
        /// <param name="keys">The published keys.</param>
        /// <exception cref="ArgumentNullException"><paramref name="agent"/> or <paramref name="keys"/> is null.</exception>
        public WebBotAuthKeySet(string agent, IReadOnlyList<WebBotAuthKey> keys)
        {
            if (agent == null)
            {
                throw new ArgumentNullException(nameof(agent));
            }
            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }
            Agent = agent;
            Keys = keys;
        }

        /// <summary>The agent origin the keys were fetched from.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Agent { get; }

        /// <summary>The published keys.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<WebBotAuthKey> Keys { get; }
    }
}
