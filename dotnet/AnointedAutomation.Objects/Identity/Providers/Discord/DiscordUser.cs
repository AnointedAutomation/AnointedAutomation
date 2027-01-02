// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Discord
{
    /// <summary>
    /// Discord's full documented User object (<c>https://docs.discord.com/developers/resources/user</c>, "User
    /// Object Structure"), as the OAuth2 <c>GET /users/@me</c> endpoint returns it. Field names follow Discord's
    /// snake_case wire JSON; snowflakes are strings. Optional or nullable fields are null when Discord omits
    /// them (e.g. <c>email</c> and <c>verified</c> need the <c>email</c> scope, <c>premium_type</c> needs
    /// <c>identify.premium</c>).
    /// </summary>
    public class DiscordUser
    {
        /// <summary>The user's banner color encoded as an integer representation of a hexadecimal color code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("accent_color", Order = 9)]
        public int? AccentColor { get; set; }

        /// <summary>The user's avatar hash, null when none is set.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("avatar", Order = 4)]
        public string? Avatar { get; set; }

        /// <summary>Data for the user's avatar decoration.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [JsonProperty("avatar_decoration_data", Order = 16)]
        public DiscordAvatarDecorationData? AvatarDecorationData { get; set; }

        /// <summary>The user's banner hash.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("banner", Order = 8)]
        public string? Banner { get; set; }

        /// <summary>Whether the user belongs to an OAuth2 application.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("bot", Order = 5)]
        public bool? Bot { get; set; }

        /// <summary>Data for the user's collectibles.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [JsonProperty("collectibles", Order = 17)]
        public DiscordCollectibles? Collectibles { get; set; }

        /// <summary>The user's Discord tag (legacy 4-digit discriminator, <c>"0"</c> for migrated usernames).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("discriminator", Order = 2)]
        public string? Discriminator { get; set; }

        /// <summary>The user's email (<c>email</c> scope).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [JsonProperty("email", Order = 12)]
        public string? Email { get; set; }

        /// <summary>The flags on the user's account (bit field).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [JsonProperty("flags", Order = 13)]
        public long? Flags { get; set; }

        /// <summary>The user's display name, if it is set. For bots, this is the application name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("global_name", Order = 3)]
        public string? GlobalName { get; set; }

        /// <summary>The user's id (snowflake), stable across every app.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("id", Order = 0)]
        public string? Id { get; set; }

        /// <summary>The user's chosen language option.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("locale", Order = 10)]
        public string? Locale { get; set; }

        /// <summary>Whether the user has two factor enabled on their account.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("mfa_enabled", Order = 7)]
        public bool? MfaEnabled { get; set; }

        /// <summary>The type of Nitro subscription on the user's account (0 None, 1 Nitro Classic, 2 Nitro, 3 Nitro Basic).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [JsonProperty("premium_type", Order = 14)]
        public int? PremiumType { get; set; }

        /// <summary>The user's primary guild (server tag).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(18)]
        [JsonProperty("primary_guild", Order = 18)]
        public DiscordPrimaryGuild? PrimaryGuild { get; set; }

        /// <summary>The public flags on the user's account (bit field).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [JsonProperty("public_flags", Order = 15)]
        public long? PublicFlags { get; set; }

        /// <summary>Whether the user is an Official Discord System user (part of the urgent message system).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("system", Order = 6)]
        public bool? System { get; set; }

        /// <summary>The user's username, not unique across the platform.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("username", Order = 1)]
        public string? Username { get; set; }

        /// <summary>Whether the email on this account has been verified (<c>email</c> scope).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("verified", Order = 11)]
        public bool? Verified { get; set; }
    }
}
