// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

namespace AnointedAutomation.Objects.Apple
{
    /// <summary>
    /// What Sign in with Apple actually gives us: the verified identity token claims, plus the one-time
    /// first-consent <c>user</c> object (null on every later sign-in). Stored at <c>User.SSO.Apple</c>.
    /// </summary>
    public class AppleSignIn
    {
        /// <summary>The verified identity token claims.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public AppleIdTokenClaims? IdToken { get; set; }

        /// <summary>The relay address named by the last email notification.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string? RelayEmail { get; set; }

        /// <summary>
        /// Whether Apple is forwarding mail from the private relay address, as last reported by an
        /// <c>email-enabled</c> / <c>email-disabled</c> server notification. Null until one arrives.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public bool? RelayEmailEnabled { get; set; }

        /// <summary>When Apple says the last email notification happened, epoch milliseconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public long? RelayEmailEventTime { get; set; }

        /// <summary>The first-consent user object, null when Apple did not send it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public AppleUser? User { get; set; }
    }
}
