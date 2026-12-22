// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

namespace AnointedAutomation.Objects.Amazon
{
    /// <summary>
    /// What Login with Amazon gives us: the <c>GET https://api.amazon.com/user/profile</c> customer profile. Stored at
    /// <c>User.SSO.Amazon</c>. Never holds an access or refresh token.
    /// </summary>
    public class AmazonLogin
    {
        /// <summary>The customer profile response.</summary>
        public AmazonProfile? Profile { get; set; }
    }
}
