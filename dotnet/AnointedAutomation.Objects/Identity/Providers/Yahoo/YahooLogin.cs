// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

namespace AnointedAutomation.Objects.Yahoo
{
    /// <summary>
    /// What Yahoo OpenID Connect sign-in gives us: the id_token / userinfo claims. Stored at <c>User.SSO.Yahoo</c>.
    /// Never holds an access or refresh token.
    /// </summary>
    public class YahooLogin
    {
        /// <summary>The verified id_token claims merged with the <c>GET /openid/v1/userinfo</c> response.</summary>
        public YahooUserInfo? UserInfo { get; set; }
    }
}
