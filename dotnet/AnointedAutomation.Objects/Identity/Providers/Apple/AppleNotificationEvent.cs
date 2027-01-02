// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using System.Runtime.Serialization;
using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Apple
{

    /// <summary>One Sign in with Apple notification event (the parsed <c>events</c> member).</summary>
    public class AppleNotificationEvent
    {
        /// <summary>The relay email, present on the email events.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("email", Order = 3)]
        public string? Email { get; set; }

        /// <summary>When the event happened, epoch MILLISECONDS as Apple sends it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("event_time", Order = 2)]
        public long EventTime { get; set; }

        /// <summary>Whether the email is a private relay address, sent as a bool or a "true"/"false" string.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("is_private_email", Order = 4)]
        [JsonConverter(typeof(AnointedAutomation.Serialization.Newtonsoft.StringOrBoolConverter))]
        public bool? IsPrivateEmail { get; set; }

        /// <summary>Apple's team-scoped user id, the same <c>sub</c> as the identity token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("sub", Order = 1)]
        public string? Sub { get; set; }

        /// <summary>What happened.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("type", Order = 0)]
        [JsonConverter(typeof(TolerantEnumConverter))]
        public AppleNotificationEventType Type { get; set; }
    }
}
