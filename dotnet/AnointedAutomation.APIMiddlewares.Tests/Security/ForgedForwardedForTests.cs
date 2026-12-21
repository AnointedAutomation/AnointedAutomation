// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Net;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.Security
{
    /// <summary>
    /// A forged X-Forwarded-For must never decide the client: the header is read only from a trusted proxy, a
    /// loopback or private address is never the client, and such an address is never banned. Tests that set the
    /// process-wide settings live here and reset them, and every test class that reads them shares the Sequential
    /// collection.
    /// </summary>
    [Collection("Sequential")]
    public sealed class ForgedForwardedForTests : IDisposable
    {
        private const string Header = "X-Real-IP";
        private const string PublicPeer = "203.0.113.7";

        public ForgedForwardedForTests()
        {
            Reset();
        }

        public void Dispose()
        {
            Reset();
        }

        /// <summary>
        /// A prober sends exactly the number of failed requests that triggers a ban while claiming loopback in the
        /// forwarded-for header; after the run, the real public peer is blocked and loopback is not. This is the
        /// whole point of the change: the ban must land on the machine that actually probed, because a ban on
        /// loopback would let the attacker keep probing and would cut off the operator's own site at the same time.
        /// </summary>
        [Fact]
        public async Task ForgedForwardedForDoesNotGetTheProbeBannedInsteadOfTheProber()
        {
            InvalidEndpointTrackerOptions options = TrackerTestOptions.Create();
            InvalidEndpointTrackerMiddleware tracker = new InvalidEndpointTrackerMiddleware(
                context => { context.Response.StatusCode = StatusCodes.Status404NotFound; return Task.CompletedTask; },
                options);

            for (int i = 0; i < options.MaxAttemptsPerWindow; i++)
            {
                DefaultHttpContext context = Make(PublicPeer, "127.0.0.1", null);
                context.Request.Path = "/.aws/credentials";
                await tracker.InvokeAsync(context);
            }

            Assert.False(IPBlacklist.IsIPBlocked("127.0.0.1"));
            Assert.True(IPBlacklist.IsIPBlocked(PublicPeer));
        }

        /// <summary>
        /// With no proxy configured as trusted, a request from a public peer that claims loopback in the forwarded-for
        /// header is still attributed to that public peer. A caller can write that header freely, so believing it
        /// would let an attacker present themselves as the server's own loopback address and never be counted or
        /// banned, while the traffic that actually deserves a ban came from an ordinary public address.
        /// </summary>
        [Fact]
        public void ForgedLoopbackForwardedForIsIgnoredWithoutTrustedProxies()
        {
            DefaultHttpContext context = Make(PublicPeer, "127.0.0.1", null);

            Assert.Equal(PublicPeer, ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// Whichever non-public address a prober claims in the forwarded-for header -- IPv4 or IPv6 loopback, a
        /// private address, or a home-router address -- a full window of junk-path probes never puts a ban on that
        /// address or on the unknown placeholder: the ban lands on the public address that actually sent the
        /// requests. This is the 2026-12-06 incident as a test: a forged header must not be able to lock out
        /// localhost or an internal machine on every service that shares the ban list.
        /// </summary>
        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("::1")]
        [InlineData("10.0.0.5")]
        [InlineData("192.168.1.1")]
        public async Task ForgedNonPublicForwardedForNeverProducesABan(string claimed)
        {
            InvalidEndpointTrackerOptions options = TrackerTestOptions.Create();
            InvalidEndpointTrackerMiddleware tracker = new InvalidEndpointTrackerMiddleware(
                context => { context.Response.StatusCode = StatusCodes.Status404NotFound; return Task.CompletedTask; },
                options);

            for (int i = 0; i < options.MaxAttemptsPerWindow; i++)
            {
                DefaultHttpContext context = Make(PublicPeer, claimed, null);
                context.Request.Path = "/.aws/credentials";
                await tracker.InvokeAsync(context);
            }

            Assert.False(IPBlacklist.IsIPBlocked(claimed));
            Assert.False(IPBlacklist.IsIPBlocked(ApiUtility.UnknownClientIp));
            Assert.True(IPBlacklist.IsIPBlocked(PublicPeer));
        }

        /// <summary>
        /// A public address written into the forwarded-for header by an untrusted peer is likewise ignored and the
        /// real peer is reported. If the header were believed, an attacker could nominate somebody else's address (a
        /// public DNS resolver here) and get that innocent third party banned by the operator's own firewall.
        /// </summary>
        [Fact]
        public void ForgedPublicForwardedForIsIgnoredWithoutTrustedProxies()
        {
            DefaultHttpContext context = Make(PublicPeer, "8.8.8.8", null);

            Assert.Equal(PublicPeer, ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// Every ASP.NET host already has ForwardedHeadersOptions with loopback in KnownProxies and KnownIPNetworks, so
        /// the mere presence of those options must not make X-Forwarded-For trusted. A request from 127.0.0.1 that
        /// names a public address stays attributed to 127.0.0.1, which keeps the default (no proxy configured) from
        /// turning into a trust of anything a local caller writes.
        /// </summary>
        [Fact]
        public void ForwardedHeadersOptionsFrameworkLoopbackDefaultsAreNotTrusted()
        {
            DefaultHttpContext context = Make("127.0.0.1", "203.0.113.9", null);
            context.RequestServices = new ServiceCollection().BuildServiceProvider();

            IPAddress? resolved = ClientIpResolver.Resolve(context, null, false);
            Assert.NotNull(resolved);
            Assert.Equal("127.0.0.1", resolved.ToString());
        }

        /// <summary>
        /// A proxy registered the ASP.NET way, in ForwardedHeadersOptions.KnownIPNetworks, is honoured as a trusted
        /// proxy, and the address taken from the chain is the right-most hop that is not itself a trusted proxy. Apps
        /// that already configure ForwardedHeaders have no second list to maintain, while the left-most entry (which
        /// any client can write) still decides nothing.
        /// </summary>
        [Fact]
        public void ForwardedHeadersOptionsKnownNetworkIsHonoredAsATrustedProxy()
        {
            DefaultHttpContext context = Make("198.51.100.200", "203.0.113.9, 198.51.100.30", null);
            ServiceCollection services = new ServiceCollection();
            services.Configure<ForwardedHeadersOptions>(options =>
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("198.51.100.0"), 24)));
            context.RequestServices = services.BuildServiceProvider();

            Assert.Equal("203.0.113.9", ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// The filtered proxy list of one ForwardedHeadersOptions instance is parsed once and reused: a proxy added to
        /// the options after the first request is not trusted, so the resolver does not re-parse and rebuild the list
        /// for every request (every middleware resolves the client IP, several times per request). The forwarded-for
        /// header from the newly added proxy is therefore ignored and the peer itself is reported.
        /// </summary>
        [Fact]
        public void ForwardedHeadersOptionsListIsBuiltOnceAndReused()
        {
            ServiceCollection services = new ServiceCollection();
            services.Configure<ForwardedHeadersOptions>(options =>
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("198.51.100.0"), 24)));
            using ServiceProvider provider = services.BuildServiceProvider();
            DefaultHttpContext first = Make("198.51.100.200", "203.0.113.9", null);
            first.RequestServices = provider;
            Assert.Equal("203.0.113.9", ApiUtility.GetClientPublicIPAddress(first));

            ForwardedHeadersOptions options = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
            options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("203.0.113.0"), 24));
            DefaultHttpContext second = Make("203.0.113.7", "8.8.8.8", null);
            second.RequestServices = provider;

            Assert.Equal("203.0.113.7", ApiUtility.GetClientPublicIPAddress(second));
        }

        /// <summary>
        /// The cache belongs to one ForwardedHeadersOptions instance, not to the process: a different host (a new
        /// service provider, so a new options instance) gets its own filtered list. If the answer were cached globally
        /// the second app would inherit the first app's proxies and trust forwarded-for traffic from the wrong peers.
        /// </summary>
        [Fact]
        public void ForwardedHeadersOptionsListIsCachedPerOptionsInstance()
        {
            ServiceCollection firstServices = new ServiceCollection();
            firstServices.Configure<ForwardedHeadersOptions>(options =>
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("198.51.100.0"), 24)));
            using ServiceProvider firstProvider = firstServices.BuildServiceProvider();
            DefaultHttpContext first = Make("198.51.100.200", "203.0.113.9", null);
            first.RequestServices = firstProvider;
            Assert.Equal("203.0.113.9", ApiUtility.GetClientPublicIPAddress(first));

            ServiceCollection secondServices = new ServiceCollection();
            secondServices.Configure<ForwardedHeadersOptions>(options =>
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("203.0.113.0"), 24)));
            using ServiceProvider secondProvider = secondServices.BuildServiceProvider();
            DefaultHttpContext second = Make("203.0.113.7", "8.8.8.8", null);
            second.RequestServices = secondProvider;

            Assert.Equal("8.8.8.8", ApiUtility.GetClientPublicIPAddress(second));
        }

        /// <summary>
        /// The carrier-grade NAT range that many mobile and broadband providers put their customers behind is
        /// recognised, with both ends of the range inside and the two neighbouring public addresses outside it. This
        /// range covers enormous numbers of real people, so a wrong boundary would either let an entire mobile network
        /// impersonate internal infrastructure or leave those subscribers unable to be recorded as abusers at all.
        /// </summary>
        [Theory]
        [InlineData("100.64.0.1", true)]
        [InlineData("100.127.255.255", true)]
        [InlineData("100.63.255.255", false)]
        [InlineData("100.128.0.0", false)]
        public void IsNonPublic_CoversTheSharedAddressSpace100_64_0_0_10(string address, bool expected)
        {
            Assert.Equal(expected, ClientIpResolver.IsNonPublic(IPAddress.Parse(address)));
        }

        /// <summary>
        /// Genuinely public addresses are not classified as non-public, including one just above the private block
        /// (an address starting 172.32, which is outside the 172.16 to 172.31 private space) and a public IPv6
        /// address. If the check were too wide, ordinary visitors would be reported as an unknown client, their
        /// failed attempts would never add up to a ban, and the abusive traffic this package exists to stop would
        /// pass through untouched while the ban list only ever grew for real attackers.
        /// </summary>
        [Theory]
        [InlineData("8.8.8.8")]
        [InlineData("203.0.113.7")]
        [InlineData("172.32.0.1")]
        [InlineData("2001:4860:4860::8888")]
        public void IsNonPublic_IsFalseForPublicAddresses(string address)
        {
            Assert.False(ClientIpResolver.IsNonPublic(IPAddress.Parse(address)));
        }

        /// <summary>
        /// Every shape of address that cannot belong to an outside visitor is classified as non-public: IPv4 and IPv6
        /// loopback, the RFC 1918 private ranges, link-local, an IPv4 address wrapped in IPv6 form, and the all-zeros
        /// unspecified address. Nothing in this suite stops a forged header from naming one of these, so if any were
        /// treated as public the firewall would ban a machine inside the operator's own network or the proxy itself,
        /// taking the site or an innocent customer offline while the real attacker keeps sending requests.
        /// </summary>
        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("::1")]
        [InlineData("10.0.0.5")]
        [InlineData("192.168.1.1")]
        [InlineData("172.16.0.1")]
        [InlineData("169.254.1.1")]
        [InlineData("fe80::1")]
        [InlineData("::ffff:127.0.0.1")]
        [InlineData("0.0.0.0")]
        public void IsNonPublic_IsTrueForLoopbackPrivateLinkLocalAndUnspecified(string address)
        {
            Assert.True(ClientIpResolver.IsNonPublic(IPAddress.Parse(address)));
        }

        /// <summary>
        /// An attempt to ban loopback, private, or the unknown-address placeholder is refused, so the address never
        /// enters the block list. The ban list is consulted for every request, and a self-inflicted entry for an
        /// internal address would lock the operator's own users, health checks, or proxy out of the site while doing
        /// nothing at all about the attacker who provoked it.
        /// </summary>
        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("::1")]
        [InlineData("10.0.0.5")]
        [InlineData("192.168.1.1")]
        [InlineData("198.51.100.255")]
        public void NonPublicAndUnknownAddressesAreNeverBanned(string address)
        {
            IPBlacklist.AddBannedIP(address, "test");

            Assert.False(IPBlacklist.IsIPBlocked(address));
        }

        /// <summary>
        /// A ban for an ordinary public attacker address is still recorded and reported as blocked. This is the
        /// counterweight to refusing internal addresses: the guard must narrow nothing else, or the whole protection
        /// would quietly stop banning anyone and every attacker would simply keep access.
        /// </summary>
        [Fact]
        public void PublicAddressesAreStillBanned()
        {
            IPBlacklist.AddBannedIP("203.0.113.50", "test");

            Assert.True(IPBlacklist.IsIPBlocked("203.0.113.50"));
        }

        /// <summary>
        /// A registered header that claims loopback is not taken as the visitor: the connection's own peer address is
        /// used instead. Anyone can send that header value, and honouring it would let a scanner hide behind loopback
        /// so that no ban could ever be recorded against the machine doing the probing.
        /// </summary>
        [Fact]
        public void RegisteredHeaderClaimingLoopbackFallsBackToThePeer()
        {
            ClientIpHeaderSetting.Configure(Header);
            DefaultHttpContext context = Make(PublicPeer, null, "127.0.0.1");

            Assert.Equal(PublicPeer, ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// An operator who registers a custom client-IP header still gets the visitor named in that header, even when
        /// the immediate peer is an internal proxy address. Without this the hardening would break deployments behind
        /// a load balancer or CDN that report the visitor in their own header, and every request would collapse into
        /// one anonymous internal address.
        /// </summary>
        [Fact]
        public void RegisteredHeaderIsStillUsed()
        {
            ClientIpHeaderSetting.Configure(Header);
            DefaultHttpContext context = Make("10.0.0.2", null, "203.0.113.20");

            Assert.Equal("203.0.113.20", ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// A trusted proxy that passes on a claim of loopback is treated like any other spoofed claim: the peer that
        /// delivered the request is the client, not the loopback address and not the unknown-address placeholder. A
        /// broken edge (or a client writing the header when the edge does not overwrite it) sends such a claim, and
        /// believing it would hide the real caller from the ban list or pin the identity on the proxy itself.
        /// </summary>
        [Fact]
        public void TrustedProxyForwardingLoopbackFallsBackToThePeer()
        {
            TrustedProxySetting.Configure(new string[] { PublicPeer });
            DefaultHttpContext context = Make(PublicPeer, "127.0.0.1", null);

            Assert.Equal(PublicPeer, ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// Even a trusted proxy passing on a loopback address does not make loopback the client; the request is
        /// reported as the unknown address instead. Site health checks and internal monitoring travel this way, so if
        /// loopback were accepted the operator's own probes would be treated as an abusive visitor and banned.
        /// </summary>
        [Fact]
        public void TrustedProxyForwardingLoopbackResolvesToTheUnknownAddress()
        {
            TrustedProxySetting.Configure(new string[] { "10.0.0.0/8" });
            DefaultHttpContext context = Make("10.0.0.2", "127.0.0.1", null);

            Assert.Equal("198.51.100.255", ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// When the request really does arrive through a trusted proxy, the address reported is the hop nearest to
        /// that proxy rather than the left-most entry, which any client can fabricate. Picking the left-most value
        /// would hand every attacker control of their own identity, so a single request could both dodge a ban and
        /// aim one at an arbitrary visitor's address.
        /// </summary>
        [Fact]
        public void TrustedProxyUsesTheRightMostUntrustedHop()
        {
            TrustedProxySetting.Configure(new string[] { "10.0.0.0/8" });
            DefaultHttpContext context = Make("10.0.0.2", "198.51.100.10, 203.0.113.9", null);

            Assert.Equal("203.0.113.9", ApiUtility.GetClientPublicIPAddress(context));
        }

        /// <summary>
        /// A proxy entry this parser cannot read (a short IPv4 form, a typo) is skipped, so it is not trusted, and a
        /// Warning names it so an operator can see why; a valid entry next to it is kept and logs nothing.
        /// </summary>
        [Fact]
        public void UnparsableProxyEntryIsSkippedAndLogged()
        {
            System.Collections.Generic.List<IpNetwork> networks = new System.Collections.Generic.List<IpNetwork>();

            using (LogStoreCapture capture = LogStoreCapture.Start())
            {
                ClientIpResolver.AddIfValid(networks, "10.1");
                Assert.Empty(networks);
                Assert.True(capture.Contains(MessageType.Warning, "'10.1'"));
                Assert.Single(capture.OfLevel(MessageType.Warning));

                ClientIpResolver.AddIfValid(networks, "198.51.100.0/24");
                Assert.Single(networks);
                Assert.Single(capture.OfLevel(MessageType.Warning));
            }
        }

        private static DefaultHttpContext Make(string peer, string? forwarded, string? realIp)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = "/forged-xff-" + Guid.NewGuid().ToString("N");
            context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
            if (forwarded != null)
            {
                context.Request.Headers["X-Forwarded-For"] = forwarded;
            }
            if (realIp != null)
            {
                context.Request.Headers[Header] = realIp;
            }
            return context;
        }

        private static void Reset()
        {
            TrustedProxySetting.Reset();
            ClientIpHeaderSetting.Reset();
            ClientIpResolver.HeaderProblemThrottle.Reset();
            ApiUtility.MissingIpThrottle.Reset();
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
        }
    }
}
