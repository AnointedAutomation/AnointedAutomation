// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Facebook
{
    /// <summary>
    /// The <c>data</c> object of the Graph <c>/debug_token</c> response (Graph API debug_token reference),
    /// as returned. Times are UNIX epoch seconds.
    /// </summary>
    public class FacebookDebugTokenData
    {
        /// <summary>The app the token was issued for.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("app_id", Order = 0)]
        public string? AppId { get; set; }

        /// <summary>The app's name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("application", Order = 2)]
        public string? Application { get; set; }

        /// <summary>When data access expires, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("data_access_expires_at", Order = 4)]
        public long? DataAccessExpiresAt { get; set; }

        /// <summary>Token expiry, epoch seconds (0 = never).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("expires_at", Order = 3)]
        public long? ExpiresAt { get; set; }

        /// <summary>Per-permission grants, each optionally limited to specific target ids (pages, groups).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("granular_scopes", Order = 9)]
        public List<FacebookGranularScope>? GranularScopes { get; set; }

        /// <summary>When the token was issued, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("issued_at", Order = 6)]
        public long? IssuedAt { get; set; }

        /// <summary>Whether the token is valid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("is_valid", Order = 5)]
        public bool? IsValid { get; set; }

        /// <summary>Permissions granted to the token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("scopes", Order = 7)]
        public List<string>? Scopes { get; set; }

        /// <summary>Token type, e.g. USER.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("type", Order = 1)]
        public string? Type { get; set; }

        /// <summary>The app-scoped user id the token belongs to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("user_id", Order = 8)]
        public string? UserId { get; set; }
    }

    /// <summary>One <c>granular_scopes</c> entry of <c>/debug_token</c>: <c>{ scope, target_ids }</c>.</summary>
    public class FacebookGranularScope
    {
        /// <summary>The permission name.</summary>
        [JsonProperty("scope")]
        public string? Scope { get; set; }

        /// <summary>Object ids the permission is limited to; absent means all.</summary>
        [JsonProperty("target_ids")]
        public List<string>? TargetIds { get; set; }
    }
}
