// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.Security;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>
    /// Proves that arguments the nullable annotations mark as required are rejected up front, and that options which
    /// are validated at startup fail with a clear message instead of a null dereference later.
    /// </summary>
    public class NullRejectionTests
    {
        private static readonly RequestDelegate Next = context => Task.CompletedTask;

        [Fact]
        public void ApiKeyAuthMiddleware_RejectsNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new ApiKeyAuthMiddleware(NullArgument.Of<RequestDelegate>(), "X-Api-Key", "key", "/api"));
            Assert.Throws<ArgumentNullException>(() => new ApiKeyAuthMiddleware(Next, NullArgument.Of<string>(), "key", "/api"));
            Assert.Throws<ArgumentException>(() => new ApiKeyAuthMiddleware(Next, string.Empty, "key", "/api"));
            Assert.Throws<ArgumentNullException>(() => new ApiKeyAuthMiddleware(Next, "X-Api-Key", "key", NullArgument.Of<string>()));
            Assert.Throws<ArgumentNullException>(() => ApiKeyAuthMiddleware.IsAuthorized("key", NullArgument.Of<byte[]>()));
        }

        [Fact]
        public void Middlewares_RejectANullNextDelegate()
        {
            Assert.Throws<ArgumentNullException>(() => new EndpointAccessMiddleware(NullArgument.Of<RequestDelegate>(), null));
            Assert.Throws<ArgumentNullException>(() => new IPBlacklistMiddleware(NullArgument.Of<RequestDelegate>()));
            Assert.Throws<ArgumentNullException>(() => new InvalidEndpointTrackerMiddleware(NullArgument.Of<RequestDelegate>(), TrackerTestOptions.Create()));
        }

        [Fact]
        public void EndpointAccessMiddleware_RejectsANullPath()
        {
            Assert.Throws<ArgumentNullException>(() => EndpointAccessMiddleware.HasBeenHitRecently(NullArgument.Of<string>()));
        }

        [Fact]
        public void IPBlacklistMiddleware_AddLog_RejectsANullMessage()
        {
            Assert.Throws<ArgumentNullException>(() => IPBlacklistMiddleware.AddLog(NullArgument.Of<AnointedAutomation.Optimization.Logging.LogMessage>()));
        }

        [Fact]
        public void FormBotGuard_WithoutASigningKey_FailsClearlyWhenAskedForAToken()
        {
            FormBotGuard guard = new FormBotGuard(new FormBotGuardOptions { Enabled = true, MinSubmitSeconds = 0 });
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => guard.CreateTimingToken());
            Assert.Contains("SigningKey", ex.Message);
        }

        [Fact]
        public void FormBotGuard_RejectsANullClockAndNullContext()
        {
            Assert.Throws<ArgumentNullException>(() => new FormBotGuard(new FormBotGuardOptions(), NullArgument.Of<Func<DateTimeOffset>>()));
            FormBotGuard guard = new FormBotGuard(new FormBotGuardOptions());
            Assert.Throws<ArgumentNullException>(() => guard.Check(NullArgument.Of<HttpContext>(), null, null));
        }

        [Fact]
        public void CaptchaVerifier_RejectsNullClientAndOptions()
        {
            CaptchaOptions options = new CaptchaOptions { Provider = CaptchaProvider.Turnstile, SecretKey = "secret" };
            Assert.Throws<ArgumentNullException>(() => new CaptchaVerifier(NullArgument.Of<HttpClient>(), options));
            Assert.Throws<ArgumentNullException>(() => new CaptchaVerifier(new HttpClient(), NullArgument.Of<CaptchaOptions>()));
        }

        [Fact]
        public void CaptchaOptions_RejectAMissingProviderAndSecret()
        {
            Assert.Throws<InvalidOperationException>(() => new CaptchaOptions { SecretKey = "secret" }.Validate());
            Assert.Throws<InvalidOperationException>(() => new CaptchaOptions { Provider = CaptchaProvider.HCaptcha }.Validate());
            Assert.Throws<InvalidOperationException>(() => new CaptchaOptions { Provider = CaptchaProvider.HCaptcha, SecretKey = "  " }.Validate());
        }

        [Fact]
        public void CountryBlockOptions_RejectAnUnsetModeAndUnknownAction()
        {
            Assert.Throws<InvalidOperationException>(() => new CountryBlockOptions { Enabled = true, UnknownCountry = UnknownCountryAction.Allow, Countries = { "DE" } }.Validate());
            Assert.Throws<InvalidOperationException>(() => new CountryBlockOptions { Enabled = true, Mode = CountryBlockMode.Block, Countries = { "DE" } }.Validate());
        }

        [Fact]
        public void ClientIpResolver_RejectsANullContext()
        {
            Assert.Throws<ArgumentNullException>(() => ClientIpResolver.Resolve(NullArgument.Of<HttpContext>(), IpNetworkList.Empty, false));
            Assert.Throws<ArgumentNullException>(() => ClientIpResolver.IsPeerTrusted(NullArgument.Of<HttpContext>(), IpNetworkList.Empty));
        }

        [Fact]
        public void CountryDataState_RejectsANullReplacement()
        {
            Assert.Throws<ArgumentNullException>(() => new CountryDataState().Replace(NullArgument.Of<ICountryLookup>()));
        }

        [Fact]
        public void IpProviderListParser_RejectsANullRangeEntry()
        {
            Assert.Throws<FormatException>(() => IpProviderListParser.Parse(IpProviderFormat.FastlyJson, new string[] { "{\"addresses\":[null],\"ipv6_addresses\":[]}" }));
            Assert.Throws<ArgumentNullException>(() => IpProviderListParser.Parse(IpProviderFormat.LineSeparated, NullArgument.Of<string[]>()));
        }

        [Fact]
        public void BanRecord_CarriesItsRequiredMembers()
        {
            BanRecord record = new BanRecord { Ip = "198.51.100.1", Reason = "test" };
            Assert.Equal("198.51.100.1", record.Ip);
            Assert.Null(record.Path);
            Assert.Null(record.UserAgent);
        }
    }
}
