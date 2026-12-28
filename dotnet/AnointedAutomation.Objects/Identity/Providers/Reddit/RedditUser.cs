// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Reddit
{
    /// <summary>
    /// Reddit's account identity as <c>GET /api/v1/me</c> returns it (<c>https://www.reddit.com/dev/api#GET_api_v1_me</c>),
    /// field-by-field from the documented "account" thing (<c>https://github.com/reddit-archive/reddit/wiki/JSON</c>)
    /// plus the identity fields <c>/api/v1/me</c> adds (<c>icon_img</c>, <c>snoovatar_img</c>, <c>verified</c>,
    /// <c>total_karma</c>, <c>is_employee</c>). Field names follow Reddit's snake_case wire JSON; times are UNIX epoch
    /// seconds. Reddit returns NO email address; <c>has_verified_email</c> only says one exists. The CSRF
    /// <c>modhash</c> is deliberately not modeled (never stored).
    /// </summary>
    public class RedditUser
    {
        /// <summary>The user's comment karma.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("comment_karma", Order = 5)]
        public int? CommentKarma { get; set; }

        /// <summary>Creation time, epoch seconds (local server time).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("created", Order = 2)]
        public double? Created { get; set; }

        /// <summary>Creation time, epoch seconds UTC.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("created_utc", Order = 3)]
        public double? CreatedUtc { get; set; }

        /// <summary>Whether the user has unread mail.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [JsonProperty("has_mail", Order = 13)]
        public bool? HasMail { get; set; }

        /// <summary>Whether the user has unread mod mail.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [JsonProperty("has_mod_mail", Order = 14)]
        public bool? HasModMail { get; set; }

        /// <summary>Whether the user has provided an email address and got it verified (the address itself is never returned).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("has_verified_email", Order = 10)]
        public bool? HasVerifiedEmail { get; set; }

        /// <summary>The user's avatar image URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [JsonProperty("icon_img", Order = 16)]
        public string? IconImg { get; set; }

        /// <summary>ID of the account; prepend <c>t2_</c> to get the fullname.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("id", Order = 0)]
        public string? Id { get; set; }

        /// <summary>Number of unread messages in the inbox.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [JsonProperty("inbox_count", Order = 15)]
        public int? InboxCount { get; set; }

        /// <summary>Whether this account is a Reddit employee.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("is_employee", Order = 9)]
        public bool? IsEmployee { get; set; }

        /// <summary>Reddit gold status.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("is_gold", Order = 7)]
        public bool? IsGold { get; set; }

        /// <summary>Whether this account moderates any subreddits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("is_mod", Order = 8)]
        public bool? IsMod { get; set; }

        /// <summary>The user's link karma.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("link_karma", Order = 4)]
        public int? LinkKarma { get; set; }

        /// <summary>The account's username.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("name", Order = 1)]
        public string? Name { get; set; }

        /// <summary>Whether this account is set to be over 18.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [JsonProperty("over_18", Order = 12)]
        public bool? Over18 { get; set; }

        /// <summary>The user's Snoovatar image URL, when one is set.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [JsonProperty("snoovatar_img", Order = 17)]
        public string? SnoovatarImg { get; set; }

        /// <summary>The user's total karma.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("total_karma", Order = 6)]
        public int? TotalKarma { get; set; }

        /// <summary>Whether the account is verified.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("verified", Order = 11)]
        public bool? Verified { get; set; }
    }
}
