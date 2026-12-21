// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Reddit
{
    /// <summary>
    /// The Reddit token endpoint (<c>POST https://www.reddit.com/api/v1/access_token</c>) answer
    /// (<c>https://github.com/reddit-archive/reddit/wiki/OAuth2</c>, "Retrieving the access token"). <c>refresh_token</c>
    /// is present only for <c>duration=permanent</c>. Errors are named by the <c>error</c> field
    /// (<c>unsupported_grant_type</c>, <c>invalid_grant</c>); bad client credentials answer HTTP 401. Transport only:
    /// tokens are used once and never stored (no BSON mapping).
    /// </summary>
    public class RedditTokenResponse
    {
        /// <summary>The access token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? AccessToken { get; set; }

        /// <summary>Error code on a refused exchange (e.g. <c>invalid_grant</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("error", Order = 5)]
        public string? Error { get; set; }

        /// <summary>Seconds until the access token expires.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("expires_in", Order = 2)]
        public long? ExpiresIn { get; set; }

        /// <summary>The refresh token, only for <c>duration=permanent</c> (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("refresh_token", Order = 4)]
        public string? RefreshToken { get; set; }

        /// <summary>The space-separated scopes Reddit granted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("scope", Order = 3)]
        public string? Scope { get; set; }

        /// <summary>The token type, <c>bearer</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("token_type", Order = 1)]
        public string? TokenType { get; set; }
    }
}
