// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Google
{
    //* JsonProperty(PropertyName = "name") attribute used here
    //* to map json property name with object property name
    //* while deseralizing a json into object
    /// <summary>
    /// Represents a Google user profile with personal information.
    /// </summary>
    public partial class UserProfile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UserProfile"/> class.
        /// </summary>
        public UserProfile()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="UserProfile"/> class with specified properties.
        /// </summary>
        /// <param name="id">The user's Google ID.</param>
        /// <param name="email">The user's email address.</param>
        /// <param name="verifiedEmail">Whether the email is verified.</param>
        /// <param name="name">The user's full name.</param>
        /// <param name="givenName">The user's given (first) name.</param>
        /// <param name="familyName">The user's family (last) name.</param>
        /// <param name="link">The URL to the user's Google profile.</param>
        /// <param name="picture">The URL to the user's profile picture.</param>
        /// <param name="gender">The user's gender.</param>
        /// <param name="locale">The user's locale preference.</param>
        /// <param name="hd">The hosted domain for G Suite users.</param>
        public UserProfile(string id, string email, bool verifiedEmail, string name, string givenName, string familyName, string link, string picture, string gender, string locale, string hd)
        {
            this.id = id;
            this.email = email;
            this.verifiedEmail = verifiedEmail;
            this.name = name;
            this.givenName = givenName;
            this.familyName = familyName;
            this.link = link;
            this.picture = picture;
            this.gender = gender;
            this.locale = locale;
            this.hd = hd;
        }

        /// <summary>
        /// Gets or sets the user's Google ID.
        /// </summary>
        [JsonProperty("id")]
        public string? id
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user's email address.
        /// </summary>
        [JsonProperty("email")]
        public string? email
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether the user's email is verified.
        /// </summary>
        [JsonProperty("verified_email")]
        public bool verifiedEmail
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user's full name.
        /// </summary>
        [JsonProperty("name")]
        public string? name
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user's given (first) name.
        /// </summary>
        [JsonProperty("given_name")]
        public string? givenName
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user's family (last) name.
        /// </summary>
        [JsonProperty("family_name")]
        public string? familyName
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the URL to the user's Google profile.
        /// </summary>
        [JsonProperty("link")]
        public string? link
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the URL to the user's profile picture.
        /// </summary>
        [JsonProperty("picture")]
        public string? picture
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user's gender.
        /// </summary>
        [JsonProperty("gender")]
        public string? gender
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the user's locale preference.
        /// </summary>
        [JsonProperty("locale")]
        public string? locale
        {
            get; set;
        }
        /// <summary>
        /// Gets or sets the hosted domain for G Suite users.
        /// </summary>
        [JsonProperty("hd")]
        public string? hd { get; set; }
    }
}
