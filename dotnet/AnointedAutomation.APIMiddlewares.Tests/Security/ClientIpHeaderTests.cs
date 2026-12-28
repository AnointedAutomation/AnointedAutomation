// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

using static AnointedAutomation.APIMiddlewares.Tests.Security.ForwardingFixtures;

namespace AnointedAutomation.APIMiddlewares.Tests.Security
{
    /// <summary>
    /// The optional client IP header (for example X-Real-IP behind a host edge): when set, every client IP read in the
    /// package uses it, never X-Forwarded-For; when not set, nothing changes. Tests that set the process-wide
    /// setting live here and reset it, and every test class that reads the setting shares the Sequential collection.
    /// </summary>
    [Collection("Sequential")]
    public sealed class ClientIpHeaderTests : IDisposable
    {
        private const string Client = "71.236.11.10";
        private const string Edge = "89.222.1.7";

        private static readonly IpNetworkList Proxies = IpNetworkList.Parse(new string[] { "89.222.0.0/16" });

        public ClientIpHeaderTests()
        {
            ClientIpHeaderSetting.Reset();
            ClientIpResolver.HeaderProblemThrottle.Reset();
            ApiUtility.MissingIpThrottle.Reset();
            IPBlacklist.ClearBlacklist();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
        }

        [Fact]
        public void AddClientIpHeader_SetsTheSettingForTheWholeProcess()
        {
            ServiceCollection services = new ServiceCollection();
            Assert.Same(services, services.AddClientIpHeader(Header));
            Assert.Equal(Header, ClientIpHeaderSetting.Current);
            Assert.Throws<ArgumentNullException>(() => NullArgument.Of<IServiceCollection>().AddClientIpHeader(Header));
            Assert.Throws<ArgumentException>(() => services.AddClientIpHeader(""));
        }

        [Fact]
        public void ApiUtility_GarbledHeaderUsesThePeerAndWarns()
        {
            DefaultHttpContext context = Make(Edge, "definitely not an ip", "198.51.100.77");
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                Assert.Equal(Edge, ApiUtility.GetClientPublicIPAddress(context, Header));
                Assert.Single(capture.Seen);
            }
        }

        /// <summary>
        /// When both the connection and the registered header claim a loopback address, the utility reports the
        /// unknown-address placeholder rather than loopback. Loopback means "this machine", not a visitor, so treating
        /// it as a client would let local traffic be counted and banned, cutting off the site's own health checks.
        /// </summary>
        [Fact]
        public void ApiUtility_LoopbackAddressStillMapsToTheUnknownAddress()
        {
            // Both the header and the peer claim loopback; a non-public address is never the client.
            DefaultHttpContext context = Make("127.0.0.1", "::1", null);
            Assert.Equal("198.51.100.255", ApiUtility.GetClientPublicIPAddress(context, Header));
        }

        [Fact]
        public void ApiUtility_MissingHeaderUsesThePeerNeverXForwardedForAndWarns()
        {
            DefaultHttpContext context = Make(Edge, null, "198.51.100.77");
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                Assert.Equal(Edge, ApiUtility.GetClientPublicIPAddress(context, Header));
                LogMessage warning = Assert.Single(capture.Seen);
                Assert.Equal(MessageType.Warning, warning.messageType);
            }
        }

        [Fact]
        public void ApiUtility_NoHeaderAndNoPeerIsTheUnknownAddress()
        {
            DefaultHttpContext context = Make(null, null, null);
            Assert.Equal("198.51.100.255", ApiUtility.GetClientPublicIPAddress(context, Header));
        }

        [Theory]
        [InlineData("::ffff:71.236.11.10", "71.236.11.10")]
        [InlineData("[2001:db8::1]:443", "2001:db8::1")]
        [InlineData("71.236.11.10:443", "71.236.11.10")]
        public void ApiUtility_NormalizesTheHeaderValue(string sent, string expected)
        {
            DefaultHttpContext context = Make(Edge, sent, null);
            Assert.Equal(expected, ApiUtility.GetClientPublicIPAddress(context, Header));
        }

        [Fact]
        public void ApiUtility_ParameterlessOverloadsFollowTheProcessWideSetting()
        {
            ClientIpHeaderSetting.Configure(Header);
            DefaultHttpContext context = Make(Edge, Client, "198.51.100.77");
            Assert.Equal(Client, ApiUtility.GetClientPublicIPAddress(context));
            Assert.Equal(Client, ApiUtility.GetClientPublicIPAddress(NewActionContext(context)));
        }

        [Fact]
        public void ApiUtility_UsesTheHeaderAndIgnoresXForwardedFor()
        {
            DefaultHttpContext context = Make(Edge, Client, "198.51.100.77, " + Edge);
            Assert.Equal(Client, ApiUtility.GetClientPublicIPAddress(context, Header));
            Assert.Equal(Client, ApiUtility.GetClientPublicIPAddress(NewActionContext(context), Header));
        }

        /// <summary>
        /// With no header registered and a trusted proxy range configured, the visitor is taken from the forwarded-for
        /// chain only past that trusted hop, all three public entry points agree on the same answer, an address that
        /// arrives only as the peer is reported as itself, and an IPv4 address wrapped in IPv6 form is reduced to the
        /// plain form of the same address. If the wrapping were not normalized the same visitor would appear under two
        /// different keys, so bans and rate limits could be evaded simply by connecting over a different stack.
        /// </summary>
        [Fact]
        public void ApiUtility_WithoutAHeader_UsesThePeerAndOnlyTrustedForwarding()
        {
            Assert.Null(ClientIpHeaderSetting.Current);
            TrustedProxySetting.Configure(new string[] { "89.222.0.0/16" });
            DefaultHttpContext withForwarded = Make(Edge, Client, "198.51.100.77, " + Edge);
            Assert.Equal("198.51.100.77", ApiUtility.GetClientPublicIPAddress(withForwarded));
            Assert.Equal("198.51.100.77", ApiUtility.GetClientPublicIPAddress(withForwarded, null));
            Assert.Equal("198.51.100.77", ApiUtility.GetClientPublicIPAddress(NewActionContext(withForwarded)));
            DefaultHttpContext peerOnly = Make(Edge, Client, null);
            Assert.Equal(Edge, ApiUtility.GetClientPublicIPAddress(peerOnly));
            DefaultHttpContext mapped = Make("::ffff:89.222.1.7", null, null);
            Assert.Equal(Edge, ApiUtility.GetClientPublicIPAddress(mapped));
        }

        [Fact]
        public async Task Blacklist_BlocksTheHeaderAddressAndLeavesTheEdgeAlone()
        {
            ClientIpHeaderSetting.Configure(Header);
            IPBlacklist.AddBannedIP(Client, "test");
            bool reached = false;
            IPBlacklistMiddleware middleware = new IPBlacklistMiddleware(context => { reached = true; return Task.CompletedTask; });

            DefaultHttpContext banned = Make(Edge, Client, Edge);
            await middleware.InvokeAsync(banned);
            Assert.Equal(StatusCodes.Status403Forbidden, banned.Response.StatusCode);
            Assert.False(reached);

            DefaultHttpContext other = Make(Edge, "203.0.113.50", Client);
            await middleware.InvokeAsync(other);
            Assert.True(reached);
        }

        [Fact]
        public void BotDefenseOptions_ValidateRejectsAnInvalidHeaderName()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.ClientIp.ClientIpHeader = "bad header";
            Assert.Throws<ArgumentException>(() => options.Validate());
        }

        [Fact]
        public async Task BotDefense_SectionHeaderOverridesAndXForwardedForIsIgnoredFromATrustedProxy()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.WordPress = true;
            options.HoneypotPaths.Php = true;
            options.ClientIp.TrustedProxies.Add("89.222.0.0/16");
            options.ClientIp.ClientIpHeader = Header;
            InMemoryBanStore bans = new InMemoryBanStore(() => DateTimeOffset.UtcNow);
            BotDefenseMiddleware botDefense = new BotDefenseMiddleware(
                context => Task.CompletedTask,
                Options.Create(options),
                bans,
                new NeverCalledCrawlerVerifier(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow));
            DefaultHttpContext request = Make(Edge, "::ffff:" + Client, "198.51.100.77");
            request.Request.Path = "/wp-login.php";

            await botDefense.InvokeAsync(request);

            Assert.NotNull(await bans.GetBanAsync(Client, CancellationToken.None));
            Assert.Null(await bans.GetBanAsync("198.51.100.77", CancellationToken.None));
            Assert.Null(await bans.GetBanAsync(Edge, CancellationToken.None));
        }

        [Fact]
        public async Task BotDefense_WithoutAHeader_StillUsesTheTrustedProxyRules()
        {
            Assert.Null(ClientIpHeaderSetting.Current);
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.WordPress = true;
            options.HoneypotPaths.Php = true;
            options.ClientIp.TrustedProxies.Add("89.222.0.0/16");
            InMemoryBanStore bans = new InMemoryBanStore(() => DateTimeOffset.UtcNow);
            BotDefenseMiddleware botDefense = new BotDefenseMiddleware(
                context => Task.CompletedTask,
                Options.Create(options),
                bans,
                new NeverCalledCrawlerVerifier(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow));
            DefaultHttpContext request = Make(Edge, Client, "198.51.100.77");
            request.Request.Path = "/wp-login.php";

            await botDefense.InvokeAsync(request);

            Assert.NotNull(await bans.GetBanAsync("198.51.100.77", CancellationToken.None));
            Assert.Null(await bans.GetBanAsync(Client, CancellationToken.None));
        }

        public void Dispose()
        {
            ClientIpHeaderSetting.Reset();
            ClientIpResolver.HeaderProblemThrottle.Reset();
            IPBlacklist.ClearBlacklist();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
        }

        [Fact]
        public void Effective_PrefersTheSectionValueOverTheProcessWideOne()
        {
            Assert.Null(ClientIpHeaderSetting.Effective(null));
            Assert.Equal("X-Section", ClientIpHeaderSetting.Effective("X-Section"));
            ClientIpHeaderSetting.Configure(Header);
            Assert.Equal(Header, ClientIpHeaderSetting.Effective(null));
            Assert.Equal(Header, ClientIpHeaderSetting.Effective(" "));
            Assert.Equal("X-Section", ClientIpHeaderSetting.Effective(" X-Section "));
        }

        [Fact]
        public void Options_ValidateRejectsAnInvalidHeaderName()
        {
            ClientIpOptions options = new ClientIpOptions { ClientIpHeader = "bad header" };
            Assert.Throws<ArgumentException>(() => options.Validate());
            Assert.Null(new ClientIpOptions().ClientIpHeader);
            new ClientIpOptions { ClientIpHeader = Header }.Validate();
        }

        [Theory]
        [InlineData("not-an-ip")]
        [InlineData("999.1.1.1")]
        [InlineData("1")]
        [InlineData("127.1")]
        [InlineData("71.236.11.10, 89.222.1.7")]
        [InlineData("71.236.11.10:80:90")]
        [InlineData("[2001:db8::1")]
        [InlineData("unknown")]
        public void Resolver_GarbledHeaderFallsBackToThePeerWithAWarning(string garbled)
        {
            DefaultHttpContext context = Make(Edge, garbled, "198.51.100.77");
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                Assert.NotNull(resolved);
                Assert.Equal(Edge, resolved.ToString());
                LogMessage warning = Assert.Single(capture.Seen);
                Assert.Equal(MessageType.Warning, warning.messageType);
                Assert.Contains("is not a single IP address", warning.Message);
            }
        }

        [Fact]
        public void Resolver_GarbledHeaderValueIsNeverWrittenToTheLog()
        {
            const string garbled = "garbage-7f3a9c-value";
            DefaultHttpContext context = Make(Edge, garbled, null);
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                LogMessage warning = Assert.Single(capture.Seen);
                Assert.DoesNotContain(garbled, warning.Message, StringComparison.Ordinal);
            }
        }

        [Fact]
        public void Resolver_HeaderFromPrivateNetworkPeerIsStillBelieved()
        {
            DefaultHttpContext context = Make("fd12::1", "198.51.100.20", null);
            IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
            Assert.NotNull(resolved);
            Assert.Equal("198.51.100.20", resolved.ToString());
        }

        [Fact]
        public void Resolver_IgnoresXForwardedForWhenTheHeaderIsSet_EvenFromATrustedProxy()
        {
            DefaultHttpContext context = Make(Edge, Client, "198.51.100.77, " + Edge);
            IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, true, ClientIpResolver.CloudflareEdge, Header);
            Assert.NotNull(resolved);
            Assert.Equal(Client, resolved.ToString());
        }

        [Fact]
        public void Resolver_MappedPeerFallbackIsNormalizedToo()
        {
            DefaultHttpContext context = Make("::ffff:89.222.1.7", null, null);
            IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
            Assert.NotNull(resolved);
            Assert.Equal(Edge, resolved.ToString());
        }

        [Fact]
        public void Resolver_MissingHeaderFromPrivateNetworkPeerUsesThePeerWithoutWarning()
        {
            DefaultHttpContext context = Make("fd12:3456::1", null, "198.51.100.77");
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                Assert.NotNull(resolved);
                Assert.Equal("fd12:3456::1", resolved.ToString());
                Assert.Empty(capture.Seen);
            }
        }

        [Fact]
        public void Resolver_MissingHeaderFromSharedEdgeHopStillWarns()
        {
            DefaultHttpContext context = Make("100.64.0.9", null, null);
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                Assert.Single(capture.Seen);
            }
        }

        [Fact]
        public void Resolver_MissingHeaderWarningIsThrottled()
        {
            DefaultHttpContext context = Make(Edge, null, null);
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                Assert.Single(capture.Seen);
            }
        }

        [Fact]
        public void Resolver_NeverFallsBackToXForwardedForWhenTheHeaderIsMissing()
        {
            DefaultHttpContext context = Make(Edge, null, "198.51.100.77");
            using (WarningCapture capture = new WarningCapture(context.Request.Path))
            {
                IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
                Assert.NotNull(resolved);
                Assert.Equal(Edge, resolved.ToString());
                LogMessage warning = Assert.Single(capture.Seen);
                Assert.Equal(MessageType.Warning, warning.messageType);
                Assert.Contains(Header, warning.Message);
                Assert.Contains("is missing", warning.Message);
                Assert.Contains(Edge, warning.Message);
            }
        }

        [Fact]
        public void Resolver_NoHeaderAndNoPeerReturnsNull()
        {
            DefaultHttpContext context = Make(null, null, null);
            Assert.Null(ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header));
        }

        /// <summary>
        /// One header value written many legal ways, with a port, with surrounding spaces, as an IPv4 address wrapped
        /// in IPv6 form, inside square brackets, as plain IPv6, and with an interface scope suffix, always resolves
        /// to the same address, both as text and as a parsed address. Every representation names the same visitor, so
        /// if any variant produced a different value an attacker could step around an existing ban by reformatting
        /// their address, and a scope suffix could silently break the match.
        /// </summary>
        [Theory]
        [InlineData("71.236.11.10:443", "71.236.11.10")]
        [InlineData(" 71.236.11.10 ", "71.236.11.10")]
        [InlineData("::ffff:71.236.11.10", "71.236.11.10")]
        [InlineData("[::ffff:71.236.11.10]:8080", "71.236.11.10")]
        [InlineData("2001:db8::1", "2001:db8::1")]
        [InlineData("[2001:db8::1]", "2001:db8::1")]
        [InlineData("[2001:db8::1]:443", "2001:db8::1")]
        [InlineData("2001:db8::1%5", "2001:db8::1")]
        public void Resolver_NormalizesIpv6MappedIpv4BracketsPortsAndScope(string sent, string expected)
        {
            DefaultHttpContext context = Make(Edge, sent, null);
            IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
            Assert.NotNull(resolved);
            Assert.Equal(expected, resolved.ToString());
            Assert.Equal(IPAddress.Parse(expected), resolved);
        }

        [Fact]
        public void Resolver_ShortOverloadsFollowTheProcessWideSetting()
        {
            ClientIpHeaderSetting.Configure(Header);
            DefaultHttpContext context = Make(Edge, Client, "198.51.100.77");
            IPAddress? processWide = ClientIpResolver.Resolve(context, Proxies, false);
            Assert.NotNull(processWide);
            Assert.Equal(Client, processWide.ToString());
            IPAddress? withRanges = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge);
            Assert.NotNull(withRanges);
            Assert.Equal(Client, withRanges.ToString());
        }

        [Fact]
        public void Resolver_UsesTheHeaderWhenSet()
        {
            DefaultHttpContext context = Make(Edge, Client, null);
            IPAddress? resolved = ClientIpResolver.Resolve(context, Proxies, false, ClientIpResolver.CloudflareEdge, Header);
            Assert.NotNull(resolved);
            Assert.Equal(Client, resolved.ToString());
        }

        [Fact]
        public void Resolver_WithoutAHeader_BehavesAsBefore()
        {
            DefaultHttpContext trusted = Make(Edge, Client, "198.51.100.77");
            IPAddress? trustedForwarded = ClientIpResolver.Resolve(trusted, Proxies, false, ClientIpResolver.CloudflareEdge, null);
            Assert.NotNull(trustedForwarded);
            Assert.Equal("198.51.100.77", trustedForwarded.ToString());
            IPAddress? trustedShort = ClientIpResolver.Resolve(trusted, Proxies, false);
            Assert.NotNull(trustedShort);
            Assert.Equal("198.51.100.77", trustedShort.ToString());
            DefaultHttpContext untrusted = Make("203.0.113.9", Client, "198.51.100.77");
            IPAddress? untrustedPeer = ClientIpResolver.Resolve(untrusted, Proxies, false);
            Assert.NotNull(untrustedPeer);
            Assert.Equal("203.0.113.9", untrustedPeer.ToString());
        }

        [Fact]
        public void Setting_IsNullByDefault_AndConfigureSetsAndReplaces()
        {
            Assert.Null(ClientIpHeaderSetting.Current);
            ClientIpHeaderSetting.Configure(" X-Real-IP ");
            Assert.Equal("X-Real-IP", ClientIpHeaderSetting.Current);
            ClientIpHeaderSetting.Configure("True-Client-IP");
            Assert.Equal("True-Client-IP", ClientIpHeaderSetting.Current);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("X Real IP")]
        [InlineData("X-Real-IP:")]
        [InlineData("X-Real\r\n-IP")]
        public void Setting_RejectsAnEmptyOrInvalidName(string name)
        {
            Assert.Throws<ArgumentException>(() => ClientIpHeaderSetting.Configure(name));
            Assert.Null(ClientIpHeaderSetting.Current);
        }

        [Fact]
        public void Setting_RejectsANullName()
        {
            Assert.Throws<ArgumentException>(() => ClientIpHeaderSetting.Configure(NullArgument.Of<string>()));
            Assert.Null(ClientIpHeaderSetting.Current);
        }

        [Fact]
        public async Task TrackerAndBotDefense_ResolveTheSameAddress()
        {
            ClientIpHeaderSetting.Configure(Header);
            string path = "/wp-login.php";

            InvalidEndpointTrackerMiddleware tracker = new InvalidEndpointTrackerMiddleware(
                context => { context.Response.StatusCode = StatusCodes.Status404NotFound; return Task.CompletedTask; },
                TrackerTestOptions.Create());
            DefaultHttpContext trackerRequest = Make(Edge, Client, Edge);
            trackerRequest.Request.Path = "/x/.env";
            await tracker.InvokeAsync(trackerRequest);

            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.WordPress = true;
            options.HoneypotPaths.Php = true;
            InMemoryBanStore bans = new InMemoryBanStore(() => DateTimeOffset.UtcNow);
            BotDefenseMiddleware botDefense = new BotDefenseMiddleware(
                context => Task.CompletedTask,
                Options.Create(options),
                bans,
                new NeverCalledCrawlerVerifier(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow));
            DefaultHttpContext botRequest = Make(Edge, Client, Edge);
            botRequest.Request.Path = path;
            await botDefense.InvokeAsync(botRequest);

            Assert.True(IPBlacklist.IsIPBlocked(Client));
            Assert.NotNull(await bans.GetBanAsync(Client, CancellationToken.None));
            Assert.Null(await bans.GetBanAsync(Edge, CancellationToken.None));
            Assert.False(IPBlacklist.IsIPBlocked(Edge));
        }

        [Fact]
        public async Task Tracker_RecordsAndBansTheHeaderAddressNotTheEdgeOrXForwardedFor()
        {
            ClientIpHeaderSetting.Configure(Header);
            InvalidEndpointTrackerMiddleware tracker = new InvalidEndpointTrackerMiddleware(
                context => { context.Response.StatusCode = StatusCodes.Status404NotFound; return Task.CompletedTask; },
                TrackerTestOptions.Create());
            DefaultHttpContext context = Make(Edge, Client, Edge + ", " + Edge);
            context.Request.Path = "/probe/.env";

            await tracker.InvokeAsync(context);

            Assert.True(IPBlacklist.IsIPBlocked(Client));
            Assert.False(IPBlacklist.IsIPBlocked(Edge));
        }

        private static DefaultHttpContext Make(string? peer, string? realIp, string? xff)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = "/client-ip-" + Guid.NewGuid().ToString("N");
            if (peer != null)
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
            }
            if (realIp != null)
            {
                context.Request.Headers[Header] = realIp;
            }
            if (xff != null)
            {
                context.Request.Headers["X-Forwarded-For"] = xff;
            }
            return context;
        }

        private static ActionExecutingContext NewActionContext(HttpContext http)
        {
            return new ActionExecutingContext(
                new ActionContext(http, new RouteData(), new ActionDescriptor()),
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                new object());
        }

        private sealed class NeverCalledCrawlerVerifier : ICrawlerVerifier
        {
            public Task<bool> VerifyAsync(IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("No crawler claim expected in this test.");
            }
        }

        /// <summary>Collects the warnings written while it is open for requests on one path.</summary>
        private sealed class WarningCapture : IDisposable
        {
            private readonly LogMessage.LogAddedEventHandler _handler;
            private readonly List<LogMessage> _seen = new List<LogMessage>();

            public WarningCapture(string path)
            {
                _handler = (sender, e) =>
                {
                    if (e.Log.Message != null && e.Log.Message.Contains(path, StringComparison.Ordinal))
                    {
                        lock (_seen)
                        {
                            _seen.Add(e.Log);
                        }
                    }
                };
                LogMessage.LogAdded += _handler;
            }

            public List<LogMessage> Seen
            {
                get
                {
                    lock (_seen)
                    {
                        return _seen.ToList();
                    }
                }
            }

            public void Dispose()
            {
                LogMessage.LogAdded -= _handler;
            }
        }
    }
}
