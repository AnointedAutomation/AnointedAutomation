// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Facebook
{
    /// <summary>
    /// A Graph API <c>User</c> node as <c>/me</c> returns it. Field names and types follow Meta's official
    /// Business SDK (<c>facebook_business/adobjects/user.py</c>: <c>Field</c> list and <c>_field_types</c>),
    /// limited to the fields a Facebook Login app can actually read, plus the requested <c>picture</c> edge.
    /// Every member is optional: Graph returns only the fields requested and granted.
    /// </summary>
    public class FacebookUser
    {
        /// <summary>Age bracket (<c>{ min, max }</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [JsonProperty("age_range", Order = 16)]
        public FacebookAgeRange? AgeRange { get; set; }

        /// <summary>Primary email, absent when the user did not grant it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("email", Order = 7)]
        public string? Email { get; set; }

        /// <summary>First name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("first_name", Order = 2)]
        public string? FirstName { get; set; }

        /// <summary>App-scoped user id, a STRING in Graph JSON.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("id", Order = 0)]
        public string? Id { get; set; }

        /// <summary>Last name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("last_name", Order = 3)]
        public string? LastName { get; set; }

        /// <summary>Profile link (app-scoped redirect).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("link", Order = 9)]
        public string? Link { get; set; }

        /// <summary>Locale, e.g. <c>en_US</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("locale", Order = 8)]
        public string? Locale { get; set; }

        /// <summary>Middle name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("middle_name", Order = 4)]
        public string? MiddleName { get; set; }

        /// <summary>Full display name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("name", Order = 1)]
        public string? Name { get; set; }

        /// <summary>Locale-aware name format (e.g. <c>{first} {last}</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("name_format", Order = 6)]
        public string? NameFormat { get; set; }

        /// <summary>The profile picture edge, nested as Graph returns it (<c>picture.data</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [JsonProperty("picture", Order = 17)]
        public FacebookPicture? Picture { get; set; }

        /// <summary>Profile picture URL field (distinct from the <see cref="Picture"/> edge).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [JsonProperty("profile_pic", Order = 13)]
        public string? ProfilePic { get; set; }

        /// <summary>Shortened, locale-aware name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("short_name", Order = 5)]
        public string? ShortName { get; set; }

        /// <summary>Third-party id, stable for this app.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [JsonProperty("third_party_id", Order = 15)]
        public string? ThirdPartyId { get; set; }

        /// <summary>UTC offset in hours (fractional for some zones).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [JsonProperty("timezone", Order = 12)]
        public float? Timezone { get; set; }

        /// <summary>
        /// Business-scoped token: the SAME value for this person across every app owned by the same business,
        /// so it links identities across our apps where the app-scoped <see cref="Id"/> cannot.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [JsonProperty("token_for_business", Order = 14)]
        public string? TokenForBusiness { get; set; }

        /// <summary>Last profile update, ISO-8601 as Graph sends it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("updated_time", Order = 11)]
        public string? UpdatedTime { get; set; }

        /// <summary>Whether Facebook verified the account.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("verified", Order = 10)]
        public bool? Verified { get; set; }
    }

    /// <summary>Graph <c>AgeRange</c>: either bound may be absent.</summary>
    public class FacebookAgeRange
    {
        /// <summary>Upper bound.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("max", Order = 1)]
        public int? Max { get; set; }

        /// <summary>Lower bound.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("min", Order = 0)]
        public int? Min { get; set; }
    }

    /// <summary>The <c>picture</c> edge wrapper: Graph nests the picture under <c>data</c>.</summary>
    public class FacebookPicture
    {
        /// <summary>The picture itself.</summary>
        [JsonProperty("data")]
        public FacebookPictureData? Data { get; set; }
    }

    /// <summary>Graph ProfilePictureSource: <c>{ height, width, is_silhouette, url }</c>.</summary>
    public class FacebookPictureData
    {
        /// <summary>Height in pixels.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("height", Order = 0)]
        public int? Height { get; set; }

        /// <summary>True when this is the default silhouette placeholder.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("is_silhouette", Order = 2)]
        public bool? IsSilhouette { get; set; }

        /// <summary>The picture URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("url", Order = 3)]
        public string? Url { get; set; }

        /// <summary>Width in pixels.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("width", Order = 1)]
        public int? Width { get; set; }
    }
}
