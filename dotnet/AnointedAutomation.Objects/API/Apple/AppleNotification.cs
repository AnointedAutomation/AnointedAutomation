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
        /// <summary>Issuer, always <c>https://appleid.apple.com</c>.</summary>
        [JsonProperty("iss")]
        public string? Iss { get; set; }

        /// <summary>Audience: our App ID or Services ID.</summary>
        [JsonProperty("aud")]
        public string? Aud { get; set; }

        /// <summary>Issued-at, epoch seconds.</summary>
        [JsonProperty("iat")]
        public long? Iat { get; set; }

        /// <summary>Unique token id, the dedup key for redeliveries.</summary>
        [JsonProperty("jti")]
        public string? Jti { get; set; }

        /// <summary>The event, as the raw JSON string Apple sends.</summary>
        [JsonProperty("events")]
        public string? Events { get; set; }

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

    /// <summary>One Sign in with Apple notification event (the parsed <c>events</c> member).</summary>
    public class AppleNotificationEvent
    {
        /// <summary>What happened.</summary>
        [JsonProperty("type")]
        [JsonConverter(typeof(TolerantEnumConverter))]
        public AppleNotificationEventType Type { get; set; }

        /// <summary>Apple's team-scoped user id, the same <c>sub</c> as the identity token.</summary>
        [JsonProperty("sub")]
        public string? Sub { get; set; }

        /// <summary>When the event happened, epoch MILLISECONDS as Apple sends it.</summary>
        [JsonProperty("event_time")]
        public long EventTime { get; set; }

        /// <summary>The relay email, present on the email events.</summary>
        [JsonProperty("email")]
        public string? Email { get; set; }

        /// <summary>Whether the email is a private relay address, sent as a bool or a "true"/"false" string.</summary>
        [JsonProperty("is_private_email")]
        [JsonConverter(typeof(StringOrBoolConverter))]
        public bool? IsPrivateEmail { get; set; }
    }

    /// <summary>
    /// Sign in with Apple notification event types. 0 is reserved for a type this library does not know.
    /// </summary>
    public enum AppleNotificationEventType
    {
        /// <summary>An event type this library does not recognize (any unrecognized wire string reads as this).</summary>
        [EnumMember(Value = "unknown")]
        Unknown = 0,

        /// <summary>The user stopped forwarding mail from the private relay address.</summary>
        [EnumMember(Value = "email-disabled")]
        EmailDisabled = 1,

        /// <summary>The user resumed forwarding mail from the private relay address.</summary>
        [EnumMember(Value = "email-enabled")]
        EmailEnabled = 2,

        /// <summary>The user stopped using Sign in with Apple with this app.</summary>
        [EnumMember(Value = "consent-revoked")]
        ConsentRevoked = 3,

        /// <summary>The user deleted their Apple account.</summary>
        [EnumMember(Value = "account-delete")]
        AccountDelete = 4
    }
}
