// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Google
{
    /// <summary>
    /// Represents Google OAuth token information and user details.
    /// </summary>
    public class GoogleTokenInfo
    {
        /// <summary>
        /// Gets or sets the access token for API requests.
        /// </summary>
        [JsonProperty("access_token")]
        public string? accessToken { get; set; }

        /// <summary>
        /// Gets or sets the type of token (usually "Bearer").
        /// </summary>
        [JsonProperty("token_type")]
        public string? tokenType { get; set; }

        /// <summary>
        /// Gets or sets the ID token containing user information.
        /// </summary>
        [JsonProperty("id_token")]
        public string? idToken { get; set; }

        /// <summary>
        /// Gets or sets the authorized party that requested the token.
        /// </summary>
        [JsonProperty("azp")]
        public string? azp { get; set; }

        /// <summary>
        /// Gets or sets the audience the token is intended for.
        /// </summary>
        [JsonProperty("aud")]
        public string? aud { get; set; }

        /// <summary>
        /// Gets or sets the subject identifier for the user.
        /// </summary>
        [JsonProperty("sub")]
        public string? sub { get; set; }

        /// <summary>
        /// Gets or sets the scope of access granted by the token.
        /// </summary>
        [JsonProperty("scope")]
        public string? scope { get; set; }

        /// <summary>
        /// Gets or sets the token expiration timestamp.
        /// </summary>
        [JsonProperty("exp")]
        public long exp { get; set; }

        /// <summary>
        /// Gets or sets the number of seconds until token expiration. Google sends it as <c>expires_in</c> (kept by the JSON name); it is stored as <c>expiresIn</c>.
        /// </summary>
        [JsonProperty("expires_in")]
        public long expiresIn { get; set; }

        /// <summary>
        /// Gets or sets the user's email address.
        /// </summary>
        [JsonProperty("email")]
        public string? email { get; set; }

        /// <summary>
        /// Gets or sets whether the user's email has been verified.
        /// </summary>
        [JsonProperty("email_verified")]
        public string? emailVerified { get; set; }

        /// <summary>
        /// Gets or sets the type of access granted (offline/online).
        /// </summary>
        [JsonProperty("access_type")]
        public string? accessType { get; set; }

        // Parameterless constructor
        /// <summary>
        /// Initializes a new instance of the <see cref="GoogleTokenInfo"/> class.
        /// </summary>
        public GoogleTokenInfo()
        {
        }

        // Constructor with all properties
        /// <summary>
        /// Initializes a new instance of the <see cref="GoogleTokenInfo"/> class with specified properties.
        /// </summary>
        /// <param name="azp">The authorized party that requested the token.</param>
        /// <param name="aud">The audience the token is intended for.</param>
        /// <param name="sub">The subject identifier for the user.</param>
        /// <param name="scope">The scope of access granted.</param>
        /// <param name="exp">The token expiration timestamp.</param>
        /// <param name="expiresIn">The number of seconds until token expiration.</param>
        /// <param name="email">The user's email address.</param>
        /// <param name="emailVerified">Whether the email has been verified.</param>
        /// <param name="accessType">The type of access granted.</param>
        public GoogleTokenInfo(string azp, string aud, string sub, string scope, long exp, long expiresIn, string email, string emailVerified, string accessType)
        {
            this.azp = azp;
            this.aud = aud;
            this.sub = sub;
            this.scope = scope;
            this.exp = exp;
            this.expiresIn = expiresIn;
            this.email = email;
            this.emailVerified = emailVerified;
            this.accessType = accessType;
        }
    }
}
