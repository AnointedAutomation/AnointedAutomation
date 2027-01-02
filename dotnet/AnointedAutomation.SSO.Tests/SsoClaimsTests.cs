// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Security.Claims;
using Xunit;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin.Tests
#else
namespace AnointedAutomation.SSO.Tests
#endif
{
    public partial class AnointedClaimsTests
    {
        [Theory]
        [InlineData("true", true)]
        [InlineData("True", true)]
        [InlineData("false", false)]
        [InlineData("yes", false)]
        public void EmailVerified_OnlyTrueCounts(string value, bool expected)
        {
            Assert.Equal(expected, Principal(new Claim("email_verified", value)).IsAnointedEmailVerified());
        }

        [Fact]
        public void Reads_Sub_Sid_Email()
        {
            ClaimsPrincipal principal = Principal(new Claim("sub", "u1"), new Claim("sid", "g1"), new Claim("email", AaDuplicateLiteral1));
            Assert.Equal("u1", principal.GetAnointedSubject());
            Assert.Equal("g1", principal.GetAnointedSessionId());
            Assert.Equal(AaDuplicateLiteral1, principal.GetAnointedEmail());
        }
    }
}
