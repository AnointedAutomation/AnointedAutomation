// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using AnointedAutomation.SSO.Owin;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.SSO.Owin.Tests
{
    public partial class AnointedLogoutTokenValidatorTests
    {
        private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 10, 7, 12, 0, 0, TimeSpan.Zero);
        private readonly MutableTimeProvider _clock = new MutableTimeProvider(Now);
        private readonly FakeConfigurationManager _configuration;
        private readonly TestKeys _keys = new TestKeys("k1");
        private readonly AnointedLogoutTokenValidator _validator;

        /// <summary>Builds a validator over the test key.</summary>
        public AnointedLogoutTokenValidatorTests()
        {
            _configuration = new FakeConfigurationManager(TestKeys.ConfigurationWith(_keys), null);
            _validator = CreateValidator(_configuration, _clock);
        }

        [Fact]
        public async Task KeysUnavailable_Throws()
        {
            _configuration.Fail = true;
            await Assert.ThrowsAsync<InvalidOperationException>(() => Validate(Sign(TestKeys.ValidPayload(Now))));
        }

        [Fact]
        public async Task KnownKid_DoesNotRefresh()
        {
            await Validate(Sign(TestKeys.ValidPayload(Now)));
            Assert.Equal(0, _configuration.RefreshCount);
        }

        [Fact]
        public async Task MalformedToken_LogsAWarningWithoutTheToken()
        {
            using (LogStoreCapture logs = LogStoreCapture.Start())
            {
                AnointedLogoutValidationResult result = await Validate("a.b.c");

                Assert.False(result.IsValid);
                LogMessage log = Assert.Single(logs.OfLevel(MessageType.Warning));
                Assert.NotNull(log.ExceptionType);
                string? logText = log.Message;
                Assert.NotNull(logText);
                Assert.DoesNotContain("a.b.c", logText.Split('\n')[0]);
            }
        }

        [Fact]
        public void Options_MissingClientId_Throws()
        {
            AnointedLogoutValidationOptions options = new AnointedLogoutValidationOptions { Issuer = TestKeys.Issuer };
            Assert.Throws<InvalidOperationException>(() => new AnointedLogoutTokenValidator(options, _configuration, _clock));
        }

        [Fact]
        public async Task Rejects_BadSignature()
        {
            TestKeys impostor = new TestKeys("k1");
            AnointedLogoutValidationResult result = await Validate(impostor.SignRs256(impostor.ValidHeader(), TestKeys.ValidPayload(Now)));
            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task Rejects_IatInFuture()
        {
            Dictionary<string, object> payload = TestKeys.ValidPayload(Now.AddMinutes(5));
            AnointedLogoutValidationResult result = await Validate(Sign(payload));
            Assert.False(result.IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-jwt")]
        [InlineData("a.b.c")]
        public async Task Rejects_Malformed(string token)
        {
            AnointedLogoutValidationResult result = await Validate(token);
            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task Rejects_Rs256HeaderWithEmptySignature()
        {
            AnointedLogoutValidationResult result = await Validate(TestKeys.Unsigned(_keys.ValidHeader(), TestKeys.ValidPayload(Now)));
            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task Rejects_WrongAudience()
        {
            Dictionary<string, object> payload = TestKeys.ValidPayload(Now);
            payload["aud"] = "aa_other";
            AnointedLogoutValidationResult result = await Validate(Sign(payload));
            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task Valid_OnlySid()
        {
            Dictionary<string, object> payload = TestKeys.ValidPayload(Now);
            payload.Remove("sub");
            AnointedLogoutValidationResult result = await Validate(Sign(payload));
            Assert.True(result.IsValid, result.Error);
            AnointedLogout? logout = result.Logout;
            Assert.NotNull(logout);
            Assert.Null(logout.Sub);
            Assert.Equal("grant-1", logout.Sid);
        }

        [Fact]
        public async Task Valid_Token_ReturnsLogout()
        {
            Dictionary<string, object> payload = TestKeys.ValidPayload(Now);
            AnointedLogoutValidationResult result = await Validate(Sign(payload));
            Assert.True(result.IsValid, result.Error);
            AnointedLogout? logout = result.Logout;
            Assert.NotNull(logout);
            Assert.Equal("user-1", logout.Sub);
            Assert.Equal("grant-1", logout.Sid);
            Assert.Equal((string)payload["jti"], logout.Jti);
            Assert.Equal(Now.AddMinutes(2), logout.ExpiresAt);
        }

        [Fact]
        public async Task Valid_WithinClockSkew()
        {
            _clock.Now = Now.AddMinutes(2).AddSeconds(30);
            AnointedLogoutValidationResult result = await Validate(Sign(TestKeys.ValidPayload(Now)));
            Assert.True(result.IsValid, result.Error);
        }

        /// <summary>A validator with the test issuer and client id.</summary>
        /// <param name="configuration">The key source.</param>
        /// <param name="clock">The clock.</param>
        /// <returns>The validator.</returns>
        internal static AnointedLogoutTokenValidator CreateValidator(FakeConfigurationManager configuration, TimeProvider clock)
        {
            AnointedLogoutValidationOptions options = new AnointedLogoutValidationOptions { Issuer = TestKeys.Issuer, ClientId = TestKeys.ClientId };
            return new AnointedLogoutTokenValidator(options, configuration, clock);
        }

        /// <summary>Signs a payload with the valid header.</summary>
        /// <param name="payload">The payload.</param>
        /// <returns>The token.</returns>
        private string Sign(Dictionary<string, object> payload)
        {
            return _keys.SignRs256(_keys.ValidHeader(), payload);
        }

        /// <summary>Validates a token with no cancellation.</summary>
        /// <param name="token">The token.</param>
        /// <returns>The result.</returns>
        private Task<AnointedLogoutValidationResult> Validate(string token)
        {
            return _validator.ValidateAsync(token, CancellationToken.None);
        }
    }
}
