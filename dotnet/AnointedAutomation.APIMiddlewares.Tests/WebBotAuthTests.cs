// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>
    /// Proves Web Bot Auth end to end: a request really signed with a generated P-256 key verifies against the key
    /// directory, and tampering, missing coverage, staleness, a wrong key, a replay and an unsupported algorithm are
    /// all rejected with the right status.
    /// </summary>
    public sealed class WebBotAuthTests
    {
        private const string Agent = "https://agent.example";
        private const string KeyId = "key-1";
        private const string Target = "https://shop.example/pricing?plan=pro";

        private static readonly string[] DefaultCoveredComponents = new string[] { "@authority", "@target-uri", "signature-agent" };

        [Fact]
        public async Task CrawlerVerifierAdapterRejectsAnUnmappedAgentOrigin()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest signed = Sign(key, KeyId, Target, Now(), null);
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("shop.example");
            context.Request.Path = "/pricing";
            context.Request.QueryString = new QueryString("?plan=pro");
            context.Request.Headers["User-Agent"] = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
            foreach (KeyValuePair<string, string> header in signed.Headers)
            {
                context.Request.Headers[header.Key] = header.Value;
            }
            HttpContextAccessor accessor = new HttpContextAccessor { HttpContext = context };
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            StubAddressVerifier addresses = new StubAddressVerifier(true);
            WebBotAuthCrawlerVerifier adapter = new WebBotAuthCrawlerVerifier(verifier, accessor, CrawlerOptions("https://someone-else.example"), addresses);
            bool verified = await adapter.VerifyAsync(IPAddress.Loopback, new string[] { ".googlebot.com" }, CancellationToken.None);

            Assert.False(verified);
            Assert.Equal(0, addresses.Calls);
        }

        [Fact]
        public async Task CrawlerVerifierAdapterUsesCurrentRequest()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest signed = Sign(key, KeyId, Target, Now(), null);
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("shop.example");
            context.Request.Path = "/pricing";
            context.Request.QueryString = new QueryString("?plan=pro");
            context.Request.Headers["User-Agent"] = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
            foreach (KeyValuePair<string, string> header in signed.Headers)
            {
                context.Request.Headers[header.Key] = header.Value;
            }
            HttpContextAccessor accessor = new HttpContextAccessor { HttpContext = context };
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            StubAddressVerifier addresses = new StubAddressVerifier(false);
            WebBotAuthCrawlerVerifier adapter = new WebBotAuthCrawlerVerifier(verifier, accessor, CrawlerOptions("https://agent.example"), addresses);
            bool verified = await adapter.VerifyAsync(IPAddress.Loopback, new string[] { ".googlebot.com" }, CancellationToken.None);

            Assert.True(verified);
            Assert.Equal(0, addresses.Calls);
        }

        [Fact]
        public async Task CrawlerVerifierAdapterUsesTheAddressVerifierWithoutAMappedOrigin()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest signed = Sign(key, KeyId, Target, Now(), null);
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("shop.example");
            context.Request.Path = "/pricing";
            context.Request.QueryString = new QueryString("?plan=pro");
            context.Request.Headers["User-Agent"] = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";
            foreach (KeyValuePair<string, string> header in signed.Headers)
            {
                context.Request.Headers[header.Key] = header.Value;
            }
            HttpContextAccessor accessor = new HttpContextAccessor { HttpContext = context };
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            StubAddressVerifier addresses = new StubAddressVerifier(false);
            WebBotAuthCrawlerVerifier adapter = new WebBotAuthCrawlerVerifier(verifier, accessor, CrawlerOptions(null), addresses);
            bool verified = await adapter.VerifyAsync(IPAddress.Loopback, new string[] { ".googlebot.com" }, CancellationToken.None);

            Assert.False(verified);
            Assert.Equal(1, addresses.Calls);
        }

        [Fact]
        public async Task CrawlerVerifierAdapterUsesTheAddressVerifierWithoutARequest()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());
            StubAddressVerifier addresses = new StubAddressVerifier(false);
            WebBotAuthCrawlerVerifier adapter = new WebBotAuthCrawlerVerifier(verifier, new HttpContextAccessor(), CrawlerOptions("https://agent.example"), addresses);

            bool verified = await adapter.VerifyAsync(IPAddress.Loopback, Array.Empty<string>(), CancellationToken.None);

            Assert.False(verified);
            Assert.Equal(1, addresses.Calls);
        }

        [Fact]
        public async Task DirectoryClientFetchesParsesAndCaches()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            string body = "{\"keys\":[" + Jwk(key, KeyId) + "]}";
            CountingHandler handler = new CountingHandler(body);
            WebBotAuthOptions options = new WebBotAuthOptions
            {
                ResolveHost = (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new[] { IPAddress.Parse("93.184.216.34") })
            };
            HttpWebBotAuthKeyDirectoryClient client = new HttpWebBotAuthKeyDirectoryClient(new HttpClient(handler), options);

            WebBotAuthKeySet? first = await client.GetAsync(Agent, CancellationToken.None);
            WebBotAuthKeySet? second = await client.GetAsync(Agent, CancellationToken.None);

            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.Single(first.Keys);
            Assert.Equal(KeyId, first.Keys[0].Kid);
            Assert.Equal(1, handler.Calls);
            Assert.Equal(1, client.CacheCount);
            Assert.Equal(Agent + "/.well-known/http-message-signatures-directory", handler.LastUri);
        }

        [Fact]
        public async Task DirectoryClientRefusesAPrivateAgentOrigin()
        {
            CountingHandler handler = new CountingHandler("{\"keys\":[]}");
            HttpWebBotAuthKeyDirectoryClient client = new HttpWebBotAuthKeyDirectoryClient(new HttpClient(handler), new WebBotAuthOptions());

            WebBotAuthKeySet? keys = await client.GetAsync("https://127.0.0.1", CancellationToken.None);

            Assert.Null(keys);
            Assert.Equal(0, handler.Calls);
            Assert.NotNull(client.LastFailure);
        }

        [Fact]
        public async Task DirectoryClientTreatsAResolverFailureAsBlocked()
        {
            CountingHandler handler = new CountingHandler("{\"keys\":[]}");
            WebBotAuthOptions options = new WebBotAuthOptions
            {
                ResolveHost = (_, _) => throw new SocketException()
            };
            HttpWebBotAuthKeyDirectoryClient client = new HttpWebBotAuthKeyDirectoryClient(new HttpClient(handler), options);

            WebBotAuthKeySet? keys = await client.GetAsync(Agent, CancellationToken.None);

            Assert.Null(keys);
            Assert.Equal(0, handler.Calls);
            Assert.NotNull(client.LastFailure);
        }

        [Fact]
        public async Task Ed25519IsUnsupportedWithoutAHostVerifier()
        {
            WebBotAuthKeySet keys = new WebBotAuthKeySet(Agent, new WebBotAuthKey[]
            {
                new WebBotAuthKey("OKP", "Ed25519", Base64Url.Encode(new byte[32]), null, null, null, new WebBotKeyIdentity(KeyId, "ed25519"))
            });
            string signatureInput = "sig1=(\"@authority\" \"@target-uri\" \"signature-agent\");created=" + Now() + ";keyid=\"" + KeyId + "\";alg=\"ed25519\";tag=\"web-bot-auth\"";
            Dictionary<string, string> headers = new Dictionary<string, string>
            {
                ["Signature-Agent"] = "\"" + Agent + "\"",
                ["Signature-Input"] = signatureInput,
                ["Signature"] = "sig1=:" + Convert.ToBase64String(new byte[64]) + ":"
            };
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(keys), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(new WebBotAuthRequest("GET", Target, headers));

            Assert.Equal(WebBotAuthStatus.UnsupportedAlgorithm, result.status);
            Assert.Contains("EdDSA", result.Reason, StringComparison.Ordinal);
        }

        [Fact]
        public async Task HttpSignatureAgentIsRejectedWhenHttpsIsRequired()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, KeyId, Target, Now(), null, null, "http://agent.example");
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.Malformed, result.status);
            Assert.Contains("https", result.Reason, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task MissingDirectoryIsReported()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, KeyId, Target, Now(), null);
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(null), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.DirectoryUnavailable, result.status);
        }

        [Fact]
        public async Task ReplayedNonceIsRejected()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, KeyId, Target, Now(), "same-nonce");
            WebBotAuthOptions options = new WebBotAuthOptions { ReplayGuardEnabled = true };
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), options, new WebBotAuthNonceGuard(100));

            WebBotAuthResult first = await verifier.VerifyAsync(request);
            WebBotAuthResult second = await verifier.VerifyAsync(request);

            Assert.True(first.verified, first.Reason);
            Assert.Equal(WebBotAuthStatus.InvalidSignature, second.status);
            Assert.Contains("replay", second.Reason, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void SignatureBaseUsesRfc9421Layout()
        {
            WebBotAuthSignatureInput input = WebBotAuthSignatureParser.ParseSignatureInput(
                "sig1=(\"@authority\" \"@target-uri\");created=1700000000;keyid=\"k\"")[0];
            WebBotAuthRequest request = new WebBotAuthRequest("GET", Target, new Dictionary<string, string>());

            string baseText = Encoding.UTF8.GetString(WebBotAuthSignatureParser.BuildSignatureBase(request, input));

            Assert.Equal(
                "\"@authority\": shop.example\n"
                + "\"@target-uri\": https://shop.example/pricing?plan=pro\n"
                + "\"@signature-params\": (\"@authority\" \"@target-uri\");created=1700000000;keyid=\"k\"",
                baseText);
        }

        [Fact]
        public async Task SignatureWithoutAuthorityCoverageIsRejected()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, KeyId, Target, Now(), null, new string[] { "@target-uri", "signature-agent" });
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.InvalidSignature, result.status);
            Assert.Contains("@authority", result.Reason, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SignatureWithoutTargetUriCoverageIsRejected()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, KeyId, Target, Now(), null, new string[] { "@authority", "signature-agent" });
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.InvalidSignature, result.status);
            Assert.Contains("@target-uri", result.Reason, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SignatureWithoutTheWebBotAuthTagIsRejected()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest signed = Sign(key, KeyId, Target, Now(), null);
            string signatureInput = signed.Header("Signature-Input")!.Replace(";tag=\"web-bot-auth\"", string.Empty, StringComparison.Ordinal);
            Dictionary<string, string> headers = new Dictionary<string, string>(signed.Headers)
            {
                ["Signature-Input"] = signatureInput
            };
            WebBotAuthRequest request = new WebBotAuthRequest("GET", Target, headers);
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.InvalidSignature, result.status);
            Assert.Contains("web-bot-auth", result.Reason, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SignedRequestVerifies()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, KeyId, Target, Now(), "nonce-1");
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.True(result.verified, result.Reason);
            Assert.Equal(WebBotAuthStatus.Verified, result.status);
            Assert.Equal(KeyId, result.KeyId);
            Assert.Equal(Agent, result.Agent);
        }

        [Fact]
        public async Task StaleSignatureIsRejected()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, KeyId, Target, Now() - 3600, null);
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.InvalidSignature, result.status);
            Assert.Contains("older", result.Reason, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task TamperedTargetFails()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest signed = Sign(key, KeyId, Target, Now(), null);
            WebBotAuthRequest tampered = new WebBotAuthRequest(signed.Method, "https://shop.example/other", signed.Headers);
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(tampered);

            Assert.False(result.verified);
            Assert.Equal(WebBotAuthStatus.InvalidSignature, result.status);
        }

        [Fact]
        public async Task UnknownKeyIdIsRejected()
        {
            using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            WebBotAuthRequest request = Sign(key, "other-key", Target, Now(), null);
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(Directory(key, KeyId)), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.InvalidSignature, result.status);
            Assert.Contains("other-key", result.Reason, StringComparison.Ordinal);
        }

        [Fact]
        public async Task UnsignedRequestIsReported()
        {
            WebBotAuthRequest request = new WebBotAuthRequest("GET", Target, new Dictionary<string, string>());
            WebBotAuthVerifier verifier = new WebBotAuthVerifier(new StubDirectory(null), new WebBotAuthOptions());

            WebBotAuthResult result = await verifier.VerifyAsync(request);

            Assert.Equal(WebBotAuthStatus.Unsigned, result.status);
            Assert.False(result.verified);
        }

        private static IOptions<BotDefenseOptions> CrawlerOptions(string? allowedOrigin)
        {
            List<string> origins = new List<string>();
            if (allowedOrigin != null)
            {
                origins.Add(allowedOrigin);
            }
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
                            SignatureAgentOrigins = origins
                        }
                    }
                }
            });
        }

        private static WebBotAuthKeySet Directory(ECDsa key, string keyId)
        {
            ECParameters parameters = key.ExportParameters(false);
            return new WebBotAuthKeySet(Agent, new WebBotAuthKey[]
            {
                new WebBotAuthKey("EC", "P-256", Base64Url.Encode(parameters.Q.X!), Base64Url.Encode(parameters.Q.Y!), null, null, new WebBotKeyIdentity(keyId, "ecdsa-p256-sha256"))
            });
        }

        private static string Jwk(ECDsa key, string keyId)
        {
            ECParameters parameters = key.ExportParameters(false);
            return "{\"kty\":\"EC\",\"crv\":\"P-256\",\"x\":\"" + Base64Url.Encode(parameters.Q.X!) + "\",\"y\":\""
                + Base64Url.Encode(parameters.Q.Y!) + "\",\"kid\":\"" + keyId + "\",\"alg\":\"ecdsa-p256-sha256\"}";
        }

        private static long Now()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private static WebBotAuthRequest Sign(ECDsa key, string keyId, string targetUri, long created, string? nonce, string[]? components = null, string agent = Agent)
        {
            string[] covered = DefaultCoveredComponents;
            if (components != null)
            {
                covered = components;
            }
            StringBuilder inner = new StringBuilder("(");
            for (int i = 0; i < covered.Length; i++)
            {
                if (i > 0)
                {
                    inner.Append(' ');
                }
                inner.Append('"').Append(covered[i]).Append('"');
            }
            inner.Append(')');
            string signatureInput = "sig1=" + inner + ";created=" + created.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ";keyid=\"" + keyId + "\";alg=\"ecdsa-p256-sha256\";tag=\"web-bot-auth\"";
            if (nonce != null)
            {
                signatureInput += ";nonce=\"" + nonce + "\"";
            }
            Dictionary<string, string> headers = new Dictionary<string, string>
            {
                ["Signature-Agent"] = "\"" + agent + "\"",
                ["Signature-Input"] = signatureInput
            };
            WebBotAuthRequest unsigned = new WebBotAuthRequest("GET", targetUri, headers);
            WebBotAuthSignatureInput input = WebBotAuthSignatureParser.ParseSignatureInput(signatureInput)[0];
            byte[] baseBytes = WebBotAuthSignatureParser.BuildSignatureBase(unsigned, input);
            byte[] signature = key.SignData(baseBytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            headers["Signature"] = "sig1=:" + Convert.ToBase64String(signature) + ":";
            return new WebBotAuthRequest("GET", targetUri, headers);
        }

        private sealed class CountingHandler : HttpMessageHandler
        {
            private readonly string _body;

            public CountingHandler(string body)
            {
                _body = body;
            }

            public int Calls { get; private set; }

            public string? LastUri { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Calls++;
                Assert.NotNull(request.RequestUri);
                LastUri = request.RequestUri.ToString();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_body, Encoding.UTF8, "application/json"),
                    RequestMessage = request
                });
            }
        }

        private sealed class StubAddressVerifier : ICrawlerVerifier
        {
            private readonly bool _answer;

            public StubAddressVerifier(bool answer)
            {
                _answer = answer;
            }

            public int Calls { get; private set; }

            public Task<bool> VerifyAsync(IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
            {
                Calls++;
                return Task.FromResult(_answer);
            }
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
