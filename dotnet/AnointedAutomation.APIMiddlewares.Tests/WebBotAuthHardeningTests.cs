// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth;
using AnointedAutomation.Optimization.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>
    /// Pins the review fixes for Web Bot Auth: nonce retention is capped and partitioned per signer, the crawler
    /// adapter keeps reverse DNS for crawlers that do not sign, the DI registration leaves the host's HttpClient
    /// alone, and a malformed signature is logged before it is reported.
    /// </summary>
    [Collection("Sequential")]
    public sealed class WebBotAuthHardeningTests
    {
        private const string Agent = "https://agent.example";
        private const string KeyId = "key-1";
        private const string Target = "https://shop.example/pricing?plan=pro";

        private DateTimeOffset _now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void AddWebBotAuthCrawlerVerifierWrapsTheRegisteredVerifier()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddWebBotAuth(options => { });
            services.AddSingleton<IOptions<BotDefenseOptions>>(CrawlerOptions(Agent));
            services.AddSingleton<ICrawlerVerifier, ReverseDnsCrawlerVerifier>();
            services.AddWebBotAuthCrawlerVerifier();
            using ServiceProvider provider = services.BuildServiceProvider();

            Assert.IsType<WebBotAuthCrawlerVerifier>(provider.GetRequiredService<ICrawlerVerifier>());
            Assert.Single(services, d => d.ServiceType == typeof(ICrawlerVerifier));
        }

        [Fact]
        public async Task AddWebBotAuthLeavesTheHostHttpClientAndStillRefusesAPrivateAddress()
        {
            using HttpClient hostClient = new HttpClient();
            ServiceCollection services = new ServiceCollection();
            services.AddSingleton(hostClient);
            services.AddWebBotAuth(options =>
            {
                options.ResolveHost = (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new IPAddress[] { IPAddress.Parse("10.0.0.5") });
            });
            using ServiceProvider provider = services.BuildServiceProvider();

            HttpClient resolved = provider.GetRequiredService<HttpClient>();
            IWebBotAuthKeyDirectoryClient directory = provider.GetRequiredService<IWebBotAuthKeyDirectoryClient>();
            WebBotAuthKeySet? literal = await directory.GetAsync("https://127.0.0.1", CancellationToken.None);
            WebBotAuthKeySet? rebound = await directory.GetAsync("https://rebinds-to-private.example", CancellationToken.None);

            Assert.Same(hostClient, resolved);
            Assert.Null(literal);
            Assert.Null(rebound);
            HttpWebBotAuthKeyDirectoryClient concrete = Assert.IsType<HttpWebBotAuthKeyDirectoryClient>(directory);
            Assert.NotNull(concrete.LastFailure);
        }

        [Fact]
        public void AddWebBotAuthRegistersNoHttpClient()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddWebBotAuth(options => { });
            using ServiceProvider provider = services.BuildServiceProvider();

            Assert.Null(provider.GetService<HttpClient>());
            Assert.NotNull(provider.GetService<IWebBotAuthKeyDirectoryClient>());
        }

        [Fact]
        public void ExpiredNoncesAreSweptWhenASignerIsFull()
        {
            WebBotAuthNonceGuard guard = new WebBotAuthNonceGuard(2, 10, () => _now);
            Assert.True(guard.TryAccept(Agent, KeyId, "n1", _now.AddMinutes(1)));
            Assert.True(guard.TryAccept(Agent, KeyId, "n2", _now.AddMinutes(1)));
            Assert.False(guard.TryAccept(Agent, KeyId, "n3", _now.AddMinutes(1)));

            _now = _now.AddMinutes(2);

            Assert.True(guard.TryAccept(Agent, KeyId, "n3", _now.AddMinutes(1)));
            Assert.Equal(1, guard.Count);
        }

        [Fact]
        public void FullGuardOfOneSignerDoesNotBlockAnother()
        {
            WebBotAuthNonceGuard guard = new WebBotAuthNonceGuard(1, 10, () => _now);
            DateTimeOffset until = _now.AddMinutes(10);

            Assert.True(guard.TryAccept("https://a.example", "k", "n1", until));
            Assert.False(guard.TryAccept("https://a.example", "k", "n2", until));
            Assert.True(guard.TryAccept("https://b.example", "k", "n1", until));
            Assert.True(guard.TryAccept("https://a.example", "other-key", "n1", until));
            Assert.False(guard.TryAccept("https://b.example", "k", "n1", until));
        }

        [Fact]
        public async Task LongExpiresIsCappedSoTheNonceSlotFreesAfterTheAgeLimit()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthOptions options = new WebBotAuthOptions { ReplayGuardEnabled = true };
            WebBotAuthNonceGuard guard = new WebBotAuthNonceGuard(1, 10, () => _now);
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(
                new StubDirectory(Directory(key, KeyId)),
                new IWebBotAuthSignatureVerifier[] { new BclWebBotAuthSignatureVerifier() },
                options,
                guard,
                () => _now);
            long year2100 = new DateTimeOffset(2100, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

            WebBotAuthResult first = await verifier.VerifyAsync(Sign(key, _now.ToUnixTimeSeconds(), year2100, "nonce-a"));
            WebBotAuthResult blocked = await verifier.VerifyAsync(Sign(key, _now.ToUnixTimeSeconds(), year2100, "nonce-b"));
            _now = _now + options.MaxSignatureAge + options.ClockSkew + TimeSpan.FromSeconds(1);
            WebBotAuthResult later = await verifier.VerifyAsync(Sign(key, _now.ToUnixTimeSeconds(), year2100, "nonce-c"));

            Assert.True(first.verified, first.Reason);
            Assert.False(blocked.verified);
            Assert.True(later.verified, later.Reason);
            Assert.Equal(1, guard.Count);
        }

        /// <summary>
        /// Proves that a key whose coordinates do not decode fails closed and logs a warning naming the key id with the exception.
        /// </summary>
        [Fact]
        public void MalformedKeyCoordinatesFailClosedAndLogWarningWithTheKeyId()
        {
            string keyId = "bad-key-" + Guid.NewGuid().ToString("N");
            WebBotAuthKey badKey = new WebBotAuthKey("EC", "P-256", "not base64!", "not base64!", null, null, new WebBotKeyIdentity(keyId, "ecdsa-p256-sha256"));
            BclWebBotAuthSignatureVerifier verifier = new BclWebBotAuthSignatureVerifier();

            WebBotAuthSignatureCheck check = verifier.Verify("ES256", badKey, new byte[] { 1 }, new byte[] { 2 });

            Assert.Equal(WebBotAuthSignatureCheck.Invalid, check);
            LogMessage log = IPBlacklistMiddleware.GetLogs().Single(l => l.Message != null && l.Message.Contains(keyId, StringComparison.Ordinal));
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Contains("FormatException", log.ExceptionType, StringComparison.Ordinal);
        }

        [Fact]
        public async Task MalformedSignatureInputIsLoggedAtWarningWithTheException()
        {
            string agent = "https://malformed-" + Guid.NewGuid().ToString("N") + ".example";
            Dictionary<string, string> headers = new Dictionary<string, string>
            {
                ["Signature-Agent"] = "\"" + agent + "\"",
                ["Signature-Input"] = "sig1=not-an-inner-list",
                ["Signature"] = "sig1=:AAAA:"
            };
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(null), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(new WebBotAuthRequest("GET", Target, headers));

            Assert.Equal(WebBotAuthStatus.Malformed, result.status);
            LogMessage log = IPBlacklistMiddleware.GetLogs().Single(l => l.Message != null && l.Message.Contains(agent, StringComparison.Ordinal));
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Contains("FormatException", log.ExceptionType, StringComparison.Ordinal);
        }

        [Fact]
        public void SignatureThatIsBase64IsDecodedByLabel()
        {
            IReadOnlyDictionary<string, byte[]> signatures = WebBotAuthSignatureParser.ParseSignatures("sig1=:AQID:, sig2=:BAU=:");

            Assert.Equal(new byte[] { 1, 2, 3 }, signatures["SIG1"]);
            Assert.Equal(new byte[] { 4, 5 }, signatures["sig2"]);
        }

        [Fact]
        public void SignatureThatIsNotBase64IsRejectedAsAFormatErrorNamingTheLabel()
        {
            FormatException failure = Assert.Throws<FormatException>(() => WebBotAuthSignatureParser.ParseSignatures("sig1=:not base64!:"));

            Assert.Contains("'sig1'", failure.Message, StringComparison.Ordinal);
            Assert.Contains("not valid base64", failure.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void SignerCountIsBoundedAndExpiredSignersAreDropped()
        {
            WebBotAuthNonceGuard guard = new WebBotAuthNonceGuard(5, 1, () => _now);
            Assert.True(guard.TryAccept("https://a.example", null, "n1", _now.AddMinutes(1)));
            Assert.False(guard.TryAccept("https://b.example", null, "n1", _now.AddMinutes(1)));

            _now = _now.AddMinutes(2);

            Assert.True(guard.TryAccept("https://b.example", null, "n1", _now.AddMinutes(1)));
        }

        [Fact]
        public async Task UnsignedRequestFromACrawlersRealAddressStillPassesThroughReverseDns()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("shop.example");
            context.Request.Path = "/pricing";
            context.Request.Headers["User-Agent"] = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
            HttpContextAccessor accessor = new HttpContextAccessor { HttpContext = context };
            Dictionary<string, IPHostEntry> table = new Dictionary<string, IPHostEntry>
            {
                { "66.249.66.1", new IPHostEntry { HostName = "crawl-66-249-66-1.googlebot.com." } },
                { "crawl-66-249-66-1.googlebot.com", new IPHostEntry { HostName = "crawl-66-249-66-1.googlebot.com", AddressList = new IPAddress[] { IPAddress.Parse("66.249.66.1") } } }
            };
            ReverseDnsCrawlerVerifier reverseDns = new ReverseDnsCrawlerVerifier(TimeSpan.FromHours(1), () => _now, (name, token) =>
            {
                IPHostEntry? entry;
                if (!table.TryGetValue(name, out entry))
                {
                    throw new System.Net.Sockets.SocketException(11001);
                }
                return Task.FromResult(entry);
            });
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());
            WebBotAuthCrawlerVerifier adapter = new WebBotAuthCrawlerVerifier(verifier, accessor, CrawlerOptions(Agent), reverseDns);

            bool real = await adapter.VerifyAsync(IPAddress.Parse("66.249.66.1"), new string[] { ".googlebot.com" }, CancellationToken.None);
            bool spoofed = await adapter.VerifyAsync(IPAddress.Parse("203.0.113.9"), new string[] { ".googlebot.com" }, CancellationToken.None);

            Assert.True(real);
            Assert.False(spoofed);
        }

        private static IOptions<BotDefenseOptions> CrawlerOptions(string allowedOrigin)
        {
            return Options.Create(new BotDefenseOptions
            {
                UserAgent = new UserAgentOptions
                {
                    Enabled = true,
                    GoodCrawlers = new List<GoodCrawler>
                    {
                        new GoodCrawler
                        {
                            Name = "Googlebot",
                            UserAgentFragment = "Googlebot",
                            HostSuffixes = new List<string> { ".googlebot.com" },
                            SignatureAgentOrigins = new List<string> { allowedOrigin }
                        }
                    }
                }
            });
        }

        private static WebBotAuthKeySet Directory(ECDsa key, string keyId)
        {
            ECParameters parameters = key.ExportParameters(false);
            byte[] x = parameters.Q.X == null ? throw new InvalidOperationException("No X coordinate.") : parameters.Q.X;
            byte[] y = parameters.Q.Y == null ? throw new InvalidOperationException("No Y coordinate.") : parameters.Q.Y;
            return new WebBotAuthKeySet(Agent, new WebBotAuthKey[]
            {
                new WebBotAuthKey("EC", "P-256", Base64Url.Encode(x), Base64Url.Encode(y), null, null, new WebBotKeyIdentity(keyId, "ecdsa-p256-sha256"))
            });
        }

        private static WebBotAuthRequest Sign(ECDsa key, long created, long expires, string nonce)
        {
            string signatureInput = "sig1=(\"@authority\" \"@target-uri\" \"signature-agent\");created=" + created.ToString(CultureInfo.InvariantCulture)
                + ";expires=" + expires.ToString(CultureInfo.InvariantCulture)
                + ";keyid=\"" + KeyId + "\";alg=\"ecdsa-p256-sha256\";tag=\"web-bot-auth\";nonce=\"" + nonce + "\"";
            Dictionary<string, string> headers = new Dictionary<string, string>
            {
                ["Signature-Agent"] = "\"" + Agent + "\"",
                ["Signature-Input"] = signatureInput
            };
            WebBotAuthRequest unsigned = new WebBotAuthRequest("GET", Target, headers);
            WebBotAuthSignatureInput input = WebBotAuthSignatureParser.ParseSignatureInput(signatureInput)[0];
            byte[] baseBytes = WebBotAuthSignatureParser.BuildSignatureBase(unsigned, input);
            byte[] signature = key.SignData(baseBytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            headers["Signature"] = "sig1=:" + Convert.ToBase64String(signature) + ":";
            return new WebBotAuthRequest("GET", Target, headers);
        }

        private sealed class StubDirectory : IWebBotAuthKeyDirectoryClient
        {
            private readonly WebBotAuthKeySet? _keys;

            public StubDirectory(WebBotAuthKeySet? keys)
            {
                _keys = keys;
            }

            public Task<WebBotAuthKeySet?> GetAsync(string agent, CancellationToken cancellationToken)
            {
                return Task.FromResult(_keys);
            }
        }
    }
}
