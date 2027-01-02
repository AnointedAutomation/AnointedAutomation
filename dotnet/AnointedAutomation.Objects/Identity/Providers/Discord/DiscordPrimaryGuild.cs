// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Discord
{

    /// <summary>Discord "User Primary Guild Structure".</summary>
    public class DiscordPrimaryGuild
    {
        /// <summary>The server tag badge hash.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("badge", Order = 3)]
        public string? Badge { get; set; }

        /// <summary>
        /// Whether the user is displaying the primary guild's server tag. Null when the system cleared the
        /// identity (e.g. the guild disabled tags); false when the user removed it themselves.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("identity_enabled", Order = 1)]
        public bool? IdentityEnabled { get; set; }

        /// <summary>The id (snowflake) of the user's primary guild.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("identity_guild_id", Order = 0)]
        public string? IdentityGuildId { get; set; }

        /// <summary>The text of the user's server tag (up to 4 characters).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("tag", Order = 2)]
        public string? Tag { get; set; }
    }
}
