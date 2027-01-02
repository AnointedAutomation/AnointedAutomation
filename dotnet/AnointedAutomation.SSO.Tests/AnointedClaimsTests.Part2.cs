// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.SSO;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.SSO.Tests
{

    public partial class AnointedClaimsTests
    {

        [Fact]
        public void EmailVerified_Missing_False()
        {
            Assert.False(Principal(new Claim("sub", "u1")).IsAnointedEmailVerified());
        }

        [Fact]
        public void MissingOptional_ReturnsNull()
        {
            ClaimsPrincipal principal = Principal(new Claim("sub", "u1"));
            Assert.Null(principal.GetAnointedSessionId());
            Assert.Null(principal.GetAnointedEmail());
        }

        [Fact]
        public void MissingSub_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Principal(new Claim("email", "a@b.c")).GetAnointedSubject());
        }

        [Fact]
        public void NullPrincipal_Throws()
        {
            ClaimsPrincipal principal = NullArgument.Of<ClaimsPrincipal>();
            Assert.Throws<ArgumentNullException>(() => principal.GetAnointedEmail());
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

