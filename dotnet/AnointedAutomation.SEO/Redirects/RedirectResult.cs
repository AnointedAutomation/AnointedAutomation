// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Redirects
{

    /// <summary>
    /// The result of applying the table to one path.
    /// </summary>
    public sealed class RedirectResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="applies">True when a rule matched.</param>
        /// <param name="location">The final target, or null when nothing matched.</param>
        /// <param name="statusCode">The status of the first hop, or 0 when nothing matched.</param>
        /// <param name="chain">Every source path visited, in order.</param>
        /// <param name="loop">True when the chain revisits a path.</param>
        public RedirectResult(bool applies, string? location, int statusCode, IReadOnlyList<string> chain, bool loop)
        {
            this.applies = applies;
            Location = location;
            this.statusCode = statusCode;
            Chain = chain;
            this.loop = loop;
        }

        /// <summary>True when a rule matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool applies { get; }

        /// <summary>Every source path visited, in order (the collapsed chain).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<string> Chain { get; }

        /// <summary>The final target, or null when nothing matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Location { get; }

        /// <summary>True when the chain revisits a path, which the host must not serve.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool loop { get; }

        /// <summary>The status of the first hop, or 0 when nothing matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int statusCode { get; }
    }
}
