// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

namespace AnointedAutomation.Objects.Twitch
{
    /// <summary>
    /// What Twitch sign-in gives us: the Helix <c>GET /helix/users</c> user and the OIDC id_token claims. Stored at
    /// <c>User.SSO.Twitch</c>. Never holds an access or refresh token.
    /// </summary>
    public class TwitchLogin
    {
        /// <summary>The verified id_token (or userinfo) claims.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public TwitchIdTokenClaims? IdToken { get; set; }

        /// <summary>The token owner's entry of the Get Users response.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public TwitchUser? User { get; set; }
    }
}
