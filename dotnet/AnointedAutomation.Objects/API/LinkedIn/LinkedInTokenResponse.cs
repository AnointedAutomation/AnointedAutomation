// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.LinkedIn
{
    /// <summary>
    /// The LinkedIn token endpoint (<c>POST https://www.linkedin.com/oauth/v2/accessToken</c>) answer, every documented
    /// field (<c>https://learn.microsoft.com/en-us/linkedin/shared/authentication/authorization-code-flow</c>).
    /// Transport only: the tokens are used once and never stored (no BSON mapping).
    /// </summary>
    public class LinkedInTokenResponse
    {
        /// <summary>The member access token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? AccessToken { get; set; }

        /// <summary>Error code on a refused exchange (e.g. <c>invalid_request</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("error", Order = 7)]
        public string? Error { get; set; }

        /// <summary>Human-readable error text on a refused exchange.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("error_description", Order = 8)]
        public string? ErrorDescription { get; set; }

        /// <summary>Seconds until the access token expires.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("expires_in", Order = 1)]
        public long? ExpiresIn { get; set; }

        /// <summary>The OIDC id_token (returned when the <c>openid</c> scope was granted). Not needed here: the
        /// identity is read from userinfo with an access token only OUR client secret could obtain.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("id_token", Order = 6)]
        public string? IdToken { get; set; }

        /// <summary>The refresh token, for apps approved for programmatic refresh (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("refresh_token", Order = 2)]
        public string? RefreshToken { get; set; }

        /// <summary>Seconds until the refresh token expires.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("refresh_token_expires_in", Order = 3)]
        public long? RefreshTokenExpiresIn { get; set; }

        /// <summary>The scopes LinkedIn granted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("scope", Order = 4)]
        public string? Scope { get; set; }

        /// <summary>The token type. NOT in LinkedIn's field table; kept because RFC 6749 section 5.1 requires it in
        /// every successful token answer (https://datatracker.ietf.org/doc/html/rfc6749#section-5.1).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("token_type", Order = 5)]
        public string? TokenType { get; set; }
    }
}
