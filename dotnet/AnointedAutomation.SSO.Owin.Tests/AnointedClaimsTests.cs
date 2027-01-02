// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.SSO.Owin;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.Owin.Security.Notifications;
using Microsoft.Owin.Security.OpenIdConnect;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;


namespace AnointedAutomation.SSO.Owin.Tests
{
    public partial class AnointedClaimsTests
    {

        [Fact]
        public void MissingSub_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Principal(new Claim("email", "a@b.c")).GetAnointedSubject());
        }
        /// <summary>A principal with the given claims.</summary>
        /// <param name="claims">The claims.</param>
        /// <returns>The principal.</returns>
        private static ClaimsPrincipal Principal(params Claim[] claims)
        {
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        }
    }
}
