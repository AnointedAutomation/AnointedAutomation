// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using AnointedAutomation.SSO;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.SSO.Tests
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
                Assert.NotNull(log.Message);
                Assert.DoesNotContain("a.b.c", log.Message.Split('\n')[0]);
            }
        }

        [Fact]
        public async Task Valid_OnlySid()
        {
            Dictionary<string, object> payload = TestKeys.ValidPayload(Now);
            payload.Remove("sub");
            AnointedLogoutValidationResult result = await Validate(Sign(payload));
            Assert.True(result.IsValid, result.Error);
            Assert.Null(result.Logout.Sub);
            Assert.Equal("grant-1", result.Logout.Sid);
        }

        [Fact]
        public async Task Valid_Token_ReturnsLogout()
        {
            Dictionary<string, object> payload = TestKeys.ValidPayload(Now);
            AnointedLogoutValidationResult result = await Validate(Sign(payload));
            Assert.True(result.IsValid, result.Error);
            Assert.Equal("user-1", result.Logout.Sub);
            Assert.Equal("grant-1", result.Logout.Sid);
            Assert.Equal((string)payload["jti"], result.Logout.Jti);
            Assert.Equal(Now.AddMinutes(2), result.Logout.ExpiresAt);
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
