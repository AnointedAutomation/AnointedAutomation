// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

namespace AnointedAutomation.Objects.Facebook
{
    /// <summary>
    /// What Facebook Login actually gives us: the Graph <c>/me</c> user and the <c>/debug_token</c> data
    /// that verified the token. Stored at <c>User.SSO.Facebook</c>.
    /// </summary>
    public class FacebookLogin
    {
        /// <summary>The <c>/debug_token</c> data, null if not captured.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public FacebookDebugTokenData? DebugToken { get; set; }

        /// <summary>The Graph <c>/me</c> response.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public FacebookUser? User { get; set; }
    }
}
