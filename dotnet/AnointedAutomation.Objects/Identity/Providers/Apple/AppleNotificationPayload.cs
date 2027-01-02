// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using System.Runtime.Serialization;
using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Apple
{
    /// <summary>
    /// The claim set of a Sign in with Apple server-to-server notification JWT (the <c>payload</c> Apple posts
    /// to the registered notification endpoint). Modeled on apple-signin-auth's
    /// <c>AppleNotificationPayload</c>. Apple sends <c>events</c> as a JSON STRING inside the token, not as an
    /// object, so read it through <see cref="ParseEvent"/>.
    /// </summary>
    public class AppleNotificationPayload
    {
        /// <summary>Audience: our App ID or Services ID.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("aud", Order = 1)]
        public string? Aud { get; set; }

        /// <summary>The event, as the raw JSON string Apple sends.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("events", Order = 4)]
        public string? Events { get; set; }

        /// <summary>Issued-at, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("iat", Order = 2)]
        public long? Iat { get; set; }

        /// <summary>Issuer, always <c>https://appleid.apple.com</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("iss", Order = 0)]
        public string? Iss { get; set; }

        /// <summary>Unique token id, the dedup key for redeliveries.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("jti", Order = 3)]
        public string? Jti { get; set; }

        /// <summary>Parses <see cref="Events"/> into an <see cref="AppleNotificationEvent"/>; null when empty.</summary>
        public AppleNotificationEvent? ParseEvent()
        {
            if (string.IsNullOrWhiteSpace(Events))
            {
                return null;
            }

            return JsonConvert.DeserializeObject<AppleNotificationEvent>(Events);
        }
    }
}
