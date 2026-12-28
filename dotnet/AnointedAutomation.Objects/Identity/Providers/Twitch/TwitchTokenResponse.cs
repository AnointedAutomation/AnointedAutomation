// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Twitch
{
    /// <summary>
    /// The Twitch token endpoint (<c>POST https://id.twitch.tv/oauth2/token</c>) answer for the authorization_code
    /// grant (<c>https://dev.twitch.tv/docs/authentication/getting-tokens-oidc/</c>). Transport only: tokens are used
    /// once and never stored (no BSON mapping).
    /// </summary>
    public class TwitchTokenResponse
    {
        /// <summary>The user access token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? AccessToken { get; set; }

        /// <summary>Seconds until the access token expires.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("expires_in", Order = 1)]
        public long? ExpiresIn { get; set; }

        /// <summary>The signed OIDC id_token (present because the <c>openid</c> scope was requested).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("id_token", Order = 2)]
        public string? IdToken { get; set; }

        /// <summary>Error text on a refused exchange (e.g. <c>Invalid authorization code</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("message", Order = 7)]
        public string? Message { get; set; }

        /// <summary>The refresh token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("refresh_token", Order = 3)]
        public string? RefreshToken { get; set; }

        /// <summary>Twitch answers the granted scopes as a JSON array.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("scope", Order = 4)]
        public List<string>? Scope { get; set; }

        /// <summary>Error answers carry <c>status</c> + <c>message</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("status", Order = 6)]
        public int? Status { get; set; }

        /// <summary>The token type, <c>bearer</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("token_type", Order = 5)]
        public string? TokenType { get; set; }
    }
}
