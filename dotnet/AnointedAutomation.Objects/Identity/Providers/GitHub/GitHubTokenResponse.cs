// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.GitHub
{
    /// <summary>
    /// The GitHub OAuth token exchange answer (<c>POST https://github.com/login/oauth/access_token</c> with
    /// <c>Accept: application/json</c>,
    /// <c>https://docs.github.com/en/apps/oauth-apps/building-oauth-apps/authorizing-oauth-apps</c>). GitHub can answer
    /// a bad or expired code with an <c>error</c> body instead of a token (bad_verification_code,
    /// redirect_uri_mismatch,
    /// <c>https://docs.github.com/en/apps/oauth-apps/maintaining-oauth-apps/troubleshooting-oauth-app-access-token-request-errors</c>),
    /// so both are modelled. Transport only: the token is used once and never stored (no BSON mapping).
    /// </summary>
    public class GitHubTokenResponse
    {
        /// <summary>The user access token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? AccessToken { get; set; }

        /// <summary>Error code on a refused exchange (e.g. <c>bad_verification_code</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("error", Order = 3)]
        public string? Error { get; set; }

        /// <summary>Human-readable error text on a refused exchange.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("error_description", Order = 4)]
        public string? ErrorDescription { get; set; }

        /// <summary>Link to GitHub's page for the error (documented on
        /// https://docs.github.com/en/apps/oauth-apps/maintaining-oauth-apps/troubleshooting-oauth-app-access-token-request-errors).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("error_uri", Order = 5)]
        public string? ErrorUri { get; set; }

        /// <summary>The comma-separated scopes GitHub granted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("scope", Order = 1)]
        public string? Scope { get; set; }

        /// <summary>The token type, <c>bearer</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("token_type", Order = 2)]
        public string? TokenType { get; set; }
    }
}
