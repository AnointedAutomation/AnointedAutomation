// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using AnointedAutomation.SSO.Owin;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.SSO.Owin.Tests
{
    /// <summary>
    /// Proves the arguments and states the nullable annotations rule out fail with a clear message instead of a
    /// null dereference later, and that the nullable results report absence as null.
    /// </summary>
    public class NullRejectionTests
    {

        private const string AaDuplicateLiteral1 = "jti-1";
        private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 10, 7, 12, 0, 0, TimeSpan.Zero);

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void AnointedLogout_BlankJti_Throws(string jti)
        {
            Assert.Throws<ArgumentException>(() => new AnointedLogout(jti));
        }

        [Fact]
        public void AnointedLogout_KeepsJti()
        {
            AnointedLogout logout = new AnointedLogout(AaDuplicateLiteral1) { Sid = "grant-1" };
            Assert.Equal(AaDuplicateLiteral1, logout.Jti);
            Assert.Null(logout.Sub);
            Assert.Equal("grant-1", logout.Sid);
        }

        [Fact]
        public void AnointedLogout_NullJti_Throws()
        {
            Assert.Throws<ArgumentException>(() => new AnointedLogout(NullArgument.Of<string>()));
        }

        [Theory]
        [InlineData("ClientId")]
        [InlineData("ClientSecret")]
        [InlineData("RedirectUri")]
        public void ApplyTo_MissingRequiredSetting_ThrowsNamingIt(string setting)
        {
            AnointedAutomationOptions options = AnointedAutomationOptionsTests.ValidOptions();
            if (string.Equals(setting, "ClientId", StringComparison.Ordinal))
            {
                options.ClientId = null;
            }
            else if (string.Equals(setting, "ClientSecret", StringComparison.Ordinal))
            {
                options.ClientSecret = null;
            }
            else
            {
                options.RedirectUri = null;
            }
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => AnointedAutomationAppBuilderExtensions.ApplyTo(options, new Microsoft.Owin.Security.OpenIdConnect.OpenIdConnectAuthenticationOptions(options.AuthenticationType)));
            Assert.Contains(setting, ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Claims_AbsentSidAndEmail_AreNull()
        {
            ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "u1") }, "test"));
            Assert.Null(principal.GetAnointedSessionId());
            Assert.Null(principal.GetAnointedEmail());
            Assert.Throws<ArgumentNullException>(() => NullArgument.Of<ClaimsPrincipal>().GetAnointedSubject());
        }

        [Fact]
        public void ReplayStore_NullTimeProvider_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new InMemoryAnointedLogoutReplayStore(NullArgument.Of<TimeProvider>()));
        }

        [Fact]
        public void SessionCheck_ActiveAndEnded_AcceptNullReason()
        {
            Assert.Null(AnointedSessionCheck.Active(null).Reason);
            Assert.Null(AnointedSessionCheck.Ended(null).Reason);
            Assert.True(AnointedSessionCheck.Ended(null).ShouldEndSession);
            Assert.Throws<ArgumentException>(() => AnointedSessionCheck.Unknown(NullArgument.Of<string>()));
        }

        [Fact]
        public void SessionStatusClient_NullArguments_Throw()
        {
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions { ApiKey = "k", AppName = "a" };
            Assert.Throws<ArgumentNullException>(() => AnointedSessionStatusClient.Create(NullArgument.Of<AnointedSessionStatusOptions>()));
            Assert.Throws<ArgumentNullException>(() => new AnointedSessionStatusClient(NullArgument.Of<System.Net.Http.HttpClient>(), options, new AnointedSessionStatusCache(), new MutableTimeProvider(Now)));
        }

        [Fact]
        public void UseAnointedAutomation_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => AnointedAutomationAppBuilderExtensions.UseAnointedAutomation(NullArgument.Of<global::Owin.IAppBuilder>(), AnointedAutomationOptionsTests.ValidOptions()));
            Assert.Throws<ArgumentNullException>(() => new FakeAppBuilder().UseAnointedAutomation(NullArgument.Of<AnointedAutomationOptions>()));
        }

        [Fact]
        public void ValidationOptions_MissingIssuerOrClientId_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new AnointedLogoutValidationOptions { ClientId = TestKeys.ClientId }.Validate());
            Assert.Throws<InvalidOperationException>(() => new AnointedLogoutValidationOptions { Issuer = TestKeys.Issuer }.Validate());
        }

        [Fact]
        public void ValidationResult_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => AnointedLogoutValidationResult.Success(NullArgument.Of<AnointedLogout>()));
            Assert.Throws<ArgumentException>(() => AnointedLogoutValidationResult.Failure(NullArgument.Of<string>()));
        }

        [Fact]
        public void ValidationResult_SuccessCarriesLogout_FailureCarriesError()
        {
            AnointedLogout logout = new AnointedLogout(AaDuplicateLiteral1) { Sub = "u1" };
            AnointedLogoutValidationResult success = AnointedLogoutValidationResult.Success(logout);
            Assert.True(success.IsValid);
            Assert.Same(logout, success.Logout);
            Assert.Null(success.Error);

            AnointedLogoutValidationResult failure = AnointedLogoutValidationResult.Failure("token is expired");
            Assert.False(failure.IsValid);
            Assert.Null(failure.Logout);
            Assert.Equal("token is expired", failure.Error);
        }

        [Fact]
        public void Validator_NullDependencies_Throw()
        {
            FakeConfigurationManager configuration = new FakeConfigurationManager(TestKeys.ConfigurationWith(new TestKeys("k1")), null);
            MutableTimeProvider clock = new MutableTimeProvider(Now);
            AnointedLogoutValidationOptions options = new AnointedLogoutValidationOptions { Issuer = TestKeys.Issuer, ClientId = TestKeys.ClientId };
            Assert.Throws<ArgumentNullException>(() => new AnointedLogoutTokenValidator(NullArgument.Of<AnointedLogoutValidationOptions>(), configuration, clock));
            Assert.Throws<ArgumentNullException>(() => new AnointedLogoutTokenValidator(options, NullArgument.Of<IConfigurationManager<OpenIdConnectConfiguration>>(), clock));
            Assert.Throws<ArgumentNullException>(() => new AnointedLogoutTokenValidator(options, configuration, NullArgument.Of<TimeProvider>()));
        }

        [Fact]
        public async Task Validator_NullOrBlankToken_ReturnsFailedResult()
        {
            FakeConfigurationManager configuration = new FakeConfigurationManager(TestKeys.ConfigurationWith(new TestKeys("k1")), null);
            AnointedLogoutTokenValidator validator = AnointedLogoutTokenValidatorTests.CreateValidator(configuration, new MutableTimeProvider(Now));
            AnointedLogoutValidationResult missing = await validator.ValidateAsync(null, CancellationToken.None);
            Assert.False(missing.IsValid);
            Assert.Equal("logout_token is missing", missing.Error);
            AnointedLogoutValidationResult blank = await validator.ValidateAsync(" ", CancellationToken.None);
            Assert.False(blank.IsValid);
        }
    }
}
