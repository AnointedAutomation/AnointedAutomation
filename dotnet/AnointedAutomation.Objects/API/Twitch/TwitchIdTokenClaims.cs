// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Twitch
{
    /// <summary>
    /// Twitch OIDC claims, as the id_token payload or <c>GET https://id.twitch.tv/oauth2/userinfo</c> carries them
    /// ("Requesting claims", <c>https://dev.twitch.tv/docs/authentication/getting-tokens-oidc/</c>). Times are UNIX
    /// epoch seconds. The non-default claims (<c>email</c>, <c>email_verified</c>, <c>picture</c>,
    /// <c>preferred_username</c>, <c>updated_at</c>) are present only when requested through the <c>claims</c>
    /// parameter; email ones also need <c>user:read:email</c>.
    /// </summary>
    public class TwitchIdTokenClaims
    {
        /// <summary>The client ID of the application that requested the user's authorization.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("aud", Order = 0)]
        public string? Aud { get; set; }

        /// <summary>The client ID of the application that received the user's authorization.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("azp", Order = 1)]
        public string? Azp { get; set; }

        /// <summary>The user's email; null when <c>email_verified</c> is false.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("email", Order = 7)]
        public string? Email { get; set; }

        /// <summary>Whether Twitch has verified the user's email address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("email_verified", Order = 8)]
        public bool? EmailVerified { get; set; }

        /// <summary>Expiry, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("exp", Order = 2)]
        public long? Exp { get; set; }

        /// <summary>Issued-at, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("iat", Order = 3)]
        public long? Iat { get; set; }

        /// <summary>The URI of the issuing authority (<c>https://id.twitch.tv/oauth2</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("iss", Order = 4)]
        public string? Iss { get; set; }

        /// <summary>The nonce from the authorization request, when one was sent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("nonce", Order = 6)]
        public string? Nonce { get; set; }

        /// <summary>A URL to the user's profile image, or a default image.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("picture", Order = 9)]
        public string? Picture { get; set; }

        /// <summary>The user's display name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("preferred_username", Order = 10)]
        public string? PreferredUsername { get; set; }

        /// <summary>The ID of the user that authorized the app.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("sub", Order = 5)]
        public string? Sub { get; set; }

        /// <summary>When the user last updated their profile (UTC).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("updated_at", Order = 11)]
        public DateTime? UpdatedAt { get; set; }
    }
}
