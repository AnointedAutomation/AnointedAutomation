// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Yahoo
{
    /// <summary>
    /// The Yahoo token endpoint (<c>POST https://api.login.yahoo.com/oauth2/get_token</c>) answer for the
    /// authorization_code grant (<c>https://developer.yahoo.com/oauth2/guide/openid_connect/getting_started.html</c>).
    /// Transport only: tokens are used once and never stored (no BSON mapping).
    /// </summary>
    public class YahooTokenResponse
    {
        /// <summary>The access token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? AccessToken { get; set; }

        /// <summary>Error code on a refused exchange (e.g. <c>invalid_grant</c>). Yahoo's guides document NO error body;
        /// this and <see cref="ErrorDescription"/> are the RFC 6749 section 5.2 standard error fields
        /// (https://datatracker.ietf.org/doc/html/rfc6749#section-5.2).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("error", Order = 6)]
        public string? Error { get; set; }

        /// <summary>Human-readable error text on a refused exchange (RFC 6749 section 5.2, not Yahoo-documented).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("error_description", Order = 7)]
        public string? ErrorDescription { get; set; }

        /// <summary>Seconds until the access token expires.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("expires_in", Order = 2)]
        public long? ExpiresIn { get; set; }

        /// <summary>The signed OIDC id_token (present because the <c>openid</c> scope was requested).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("id_token", Order = 5)]
        public string? IdToken { get; set; }

        /// <summary>The refresh token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("refresh_token", Order = 1)]
        public string? RefreshToken { get; set; }

        /// <summary>The token type, <c>bearer</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("token_type", Order = 3)]
        public string? TokenType { get; set; }

        /// <summary>Yahoo's own GUID for the member (legacy; the OIDC <c>sub</c> is the subject we keep).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("xoauth_yahoo_guid", Order = 4)]
        public string? XoauthYahooGuid { get; set; }
    }
}
