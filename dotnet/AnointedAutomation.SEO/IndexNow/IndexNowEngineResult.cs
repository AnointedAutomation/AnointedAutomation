// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SEO.IndexNow
{

    /// <summary>One engine's answer in a multi-engine submission.</summary>
    public sealed class IndexNowEngineResult
    {
        /// <summary>Creates an engine answer.</summary>
        /// <param name="engine">The engine name (indexnow, bing or yandex).</param>
        /// <param name="endpoint">The endpoint that was called.</param>
        /// <param name="result">The engine's batch answers.</param>
        public IndexNowEngineResult(string engine, string endpoint, IndexNowResult result)
        {
            this.engine = engine;
            this.endpoint = endpoint;
            Result = result;
        }

        /// <summary>True when every batch was accepted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Accepted { get { return Result.Accepted; } }

        /// <summary>The endpoint that was called.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string endpoint { get; }

        /// <summary>The engine name (indexnow, bing or yandex).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string engine { get; }

        /// <summary>The engine's batch answers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IndexNowResult Result { get; }
    }
}
