// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Apple
{
    /// <summary>
    /// The claim set of a Sign in with Apple identity token, modeled on Apple's documentation
    /// ("Authenticating users with Sign in with Apple", identity token payload). No maintained NuGet package
    /// models this payload, so it is hand-built. Times are UNIX epoch seconds as Apple sends them. The
    /// boolean claims arrive as either booleans or "true"/"false" strings and are normalized to bool.
    /// </summary>
    public class AppleIdTokenClaims
    {
        /// <summary>Hash of the access token, when issued alongside one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("at_hash", Order = 8)]
        public string? AtHash { get; set; }

        /// <summary>Audience: our client (services) id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("aud", Order = 1)]
        public string? Aud { get; set; }

        /// <summary>Time the user authenticated, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("auth_time", Order = 9)]
        public long? AuthTime { get; set; }

        /// <summary>Hash of the authorization code, when issued alongside one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("c_hash", Order = 7)]
        public string? CHash { get; set; }

        /// <summary>The user's email (may be a private relay address).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("email", Order = 10)]
        public string? Email { get; set; }

        /// <summary>Whether Apple verified the email.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("email_verified", Order = 11)]
        [JsonConverter(typeof(AnointedAutomation.Serialization.Newtonsoft.StringOrBoolConverter))]
        public bool? EmailVerified { get; set; }

        /// <summary>Expiry, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("exp", Order = 2)]
        public long? Exp { get; set; }

        /// <summary>Issued-at, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("iat", Order = 3)]
        public long? Iat { get; set; }

        /// <summary>Whether the email is an Apple private-relay address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [JsonProperty("is_private_email", Order = 12)]
        [JsonConverter(typeof(AnointedAutomation.Serialization.Newtonsoft.StringOrBoolConverter))]
        public bool? IsPrivateEmail { get; set; }

        /// <summary>Issuer, always <c>https://appleid.apple.com</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("iss", Order = 0)]
        public string? Iss { get; set; }

        /// <summary>The nonce passed in the authorization request, when one was sent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("nonce", Order = 5)]
        public string? Nonce { get; set; }

        /// <summary>Whether the platform supports nonces.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("nonce_supported", Order = 6)]
        [JsonConverter(typeof(AnointedAutomation.Serialization.Newtonsoft.StringOrBoolConverter))]
        public bool? NonceSupported { get; set; }

        /// <summary>Apple's real-user indicator (0 Unsupported, 1 Unknown, 2 LikelyReal).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [JsonProperty("real_user_status", Order = 13)]
        public AppleRealUserStatus? RealUserStatus { get; set; }

        /// <summary>Apple's stable, team-scoped user id (the durable link key).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("sub", Order = 4)]
        public string? Sub { get; set; }

        /// <summary>The user's id under the previous team, present only during an app transfer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [JsonProperty("transfer_sub", Order = 14)]
        public string? TransferSub { get; set; }
    }

    /// <summary>
    /// Apple's <c>real_user_status</c> values. The numbering is Apple's own (0 is Unsupported, not an
    /// unknown placeholder), so the values must not be renumbered.
    /// </summary>
    public enum AppleRealUserStatus
    {
        /// <summary>The platform does not support the indicator.</summary>
        Unsupported = 0,

        /// <summary>Apple could not determine whether the user is real.</summary>
        Unknown = 1,

        /// <summary>The user is likely real.</summary>
        LikelyReal = 2
    }
}
