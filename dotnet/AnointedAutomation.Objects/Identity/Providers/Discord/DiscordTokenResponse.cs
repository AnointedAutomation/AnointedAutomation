// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Discord
{
    /// <summary>
    /// The Discord OAuth2 token endpoint (<c>POST https://discord.com/api/oauth2/token</c>) response
    /// (<c>https://discord.com/developers/docs/topics/oauth2#authorization-code-grant-access-token-response</c>).
    /// Transport only: the tokens are used once and never stored (no BSON mapping). The identity slot types
    /// (<c>DiscordUser</c>, <c>DiscordLogin</c>) are stored at <c>User.SSO.Discord</c>.
    /// </summary>
    public class DiscordTokenResponse
    {
        /// <summary>The user access token (used once, for the guild join; never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? AccessToken { get; set; }

        /// <summary>Lifetime of the access token in seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("expires_in", Order = 2)]
        public long ExpiresIn { get; set; }

        /// <summary>The refresh token (never stored).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("refresh_token", Order = 3)]
        public string? RefreshToken { get; set; }

        /// <summary>The space-separated scopes Discord granted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("scope", Order = 4)]
        public string? Scope { get; set; }

        /// <summary>The token type, <c>Bearer</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("token_type", Order = 1)]
        public string? TokenType { get; set; }
    }
}
