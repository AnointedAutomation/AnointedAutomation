// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Twitch
{
    /// <summary>
    /// One user of Twitch's Get Users response (<c>https://dev.twitch.tv/docs/api/reference/#get-users</c>,
    /// <c>data[]</c>). Field names follow Twitch's snake_case wire JSON.
    /// </summary>
    public class TwitchUser
    {
        /// <summary>The type of broadcaster: <c>affiliate</c>, <c>partner</c>, or empty for a normal broadcaster.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("broadcaster_type", Order = 4)]
        public string? BroadcasterType { get; set; }

        /// <summary>When the account was created (UTC, RFC3339).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("created_at", Order = 10)]
        public DateTime? CreatedAt { get; set; }

        /// <summary>The user's description of their channel.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("description", Order = 5)]
        public string? Description { get; set; }

        /// <summary>The user's display name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("display_name", Order = 2)]
        public string? DisplayName { get; set; }

        /// <summary>
        /// The user's VERIFIED email address; present only when the user access token has the
        /// <c>user:read:email</c> scope.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("email", Order = 9)]
        public string? Email { get; set; }

        /// <summary>An ID that identifies the user.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("id", Order = 0)]
        public string? Id { get; set; }

        /// <summary>The user's login name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("login", Order = 1)]
        public string? Login { get; set; }

        /// <summary>A URL to the user's offline image.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("offline_image_url", Order = 7)]
        public string? OfflineImageUrl { get; set; }

        /// <summary>A URL to the user's profile image.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("profile_image_url", Order = 6)]
        public string? ProfileImageUrl { get; set; }

        /// <summary>The type of user: <c>admin</c>, <c>global_mod</c>, <c>staff</c>, or empty for a normal user.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("type", Order = 3)]
        public string? Type { get; set; }

        /// <summary>Deprecated by Twitch; any value is not valid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("view_count", Order = 8)]
        public long? ViewCount { get; set; }
    }
}
