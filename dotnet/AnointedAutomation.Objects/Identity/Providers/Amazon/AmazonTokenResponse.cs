// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Amazon
{
    /// <summary>
    /// The Login with Amazon token endpoint (<c>POST https://api.amazon.com/auth/o2/token</c>) answer for the
    /// authorization code grant
    /// (<c>https://developer.amazon.com/docs/login-with-amazon/authorization-code-grant.html</c>, "Access Token
    /// Response" and "Access Token Errors"). Transport only: tokens are used once and never stored (no BSON mapping).
    /// </summary>
    public class AmazonTokenResponse
    {
        /// <summary>The access token for the user account (max 2048 bytes; never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? AccessToken { get; set; }

        /// <summary>Error code on a refused exchange (<c>invalid_request</c>, <c>invalid_client</c>,
        /// <c>invalid_grant</c>, <c>unauthorized_client</c>, <c>unsupported_grant_type</c>, <c>ServerError</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("error", Order = 4)]
        public string? Error { get; set; }

        /// <summary>Human-readable error text for the developer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("error_description", Order = 5)]
        public string? ErrorDescription { get; set; }

        /// <summary>A URI to a page with more information about the error.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("error_uri", Order = 6)]
        public string? ErrorUri { get; set; }

        /// <summary>Seconds before the access token becomes invalid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("expires_in", Order = 2)]
        public long? ExpiresIn { get; set; }

        /// <summary>A refresh token for a new access token (max 2048 bytes; never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("refresh_token", Order = 3)]
        public string? RefreshToken { get; set; }

        /// <summary>The token type, <c>bearer</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("token_type", Order = 1)]
        public string? TokenType { get; set; }
    }
}
