// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>One temporary ban. Every field is filled, so a ban list can always say who, what, when and why.</summary>
    public sealed class BanRecord
    {
        /// <summary>Gets or sets the rule family that banned the IP.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public BanCategory Category { get; set; }

        /// <summary>Gets or sets when the ban was created.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>Gets or sets when the ban ends.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public DateTimeOffset ExpiresAt { get; set; }

        /// <summary>Gets or sets the banned IP text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required string Ip { get; set; }

        /// <summary>Gets or sets the request path that caused the ban (null for a manual ban without one).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Path { get; set; }

        /// <summary>Gets or sets why the IP was banned (the rule that fired and the path).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public required string Reason { get; set; }

        /// <summary>Gets or sets the User-Agent of the request that caused the ban.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? UserAgent { get; set; }
    }
}
