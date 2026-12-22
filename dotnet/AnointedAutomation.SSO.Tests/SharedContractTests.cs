// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Reflection;
using Xunit;

namespace AnointedAutomation.SSO.Tests
{
    public sealed class SharedContractTests
    {
        [Theory]
        [InlineData(typeof(AnointedClaims))]
        [InlineData(typeof(AnointedLogoutValidationOptions))]
        [InlineData(typeof(AnointedSessionCheck))]
        [InlineData(typeof(AnointedSessionOutcome))]
        public void ExistingSsoReferencesResolveToObjects(Type contract)
        {
            Assembly sso = typeof(AnointedAutomationOptions).Assembly;
            Assert.Equal("AnointedAutomation.Objects", contract.Assembly.GetName().Name);
            Assert.Contains(contract, sso.GetForwardedTypes());
        }
    }
}
