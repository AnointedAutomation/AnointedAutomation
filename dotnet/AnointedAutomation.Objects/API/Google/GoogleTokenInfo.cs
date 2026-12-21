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

        /// <summary>
        /// Gets or sets the access token for API requests.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("access_token", Order = 0)]
        public string? accessToken { get; set; }

        /// <summary>
        /// Gets or sets the type of access granted (offline/online).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("access_type", Order = 11)]
        public string? accessType { get; set; }

        /// <summary>
        /// Gets or sets the audience the token is intended for.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("aud", Order = 4)]
        public string? aud { get; set; }

        /// <summary>
        /// Gets or sets the authorized party that requested the token.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("azp", Order = 3)]
        public string? azp { get; set; }

        /// <summary>
        /// Gets or sets the user's email address.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("email", Order = 9)]
        public string? email { get; set; }

        /// <summary>
        /// Gets or sets whether the user's email has been verified.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("email_verified", Order = 10)]
        public string? emailVerified { get; set; }

        /// <summary>
        /// Gets or sets the token expiration timestamp.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("exp", Order = 7)]
        public long exp { get; set; }

        /// <summary>
        /// Gets or sets the number of seconds until token expiration. Google sends it as <c>expires_in</c> (kept by the JSON name); it is stored as <c>expiresIn</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("expires_in", Order = 8)]
        public long expiresIn { get; set; }

        /// <summary>
        /// Gets or sets the ID token containing user information.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("id_token", Order = 2)]
        public string? idToken { get; set; }

        /// <summary>
        /// Gets or sets the scope of access granted by the token.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("scope", Order = 6)]
        public string? scope { get; set; }

        /// <summary>
        /// Gets or sets the subject identifier for the user.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("sub", Order = 5)]
        public string? sub { get; set; }

        /// <summary>
        /// Gets or sets the type of token (usually "Bearer").
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("token_type", Order = 1)]
        public string? tokenType { get; set; }
    }
}
