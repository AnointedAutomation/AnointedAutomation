// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.Security
{
    /// <summary>
    /// The trusted proxy setting and the warnings for a header that claims a non-public address. The setting and the
    /// log throttles are process-wide, so every test here resets them before and after, and the class shares the
    /// Sequential collection with the other tests that read them.
    /// </summary>
    [Collection("Sequential")]
    public sealed class NonPublicAndTrustedProxyTests : IDisposable
    {
        private const string Header = "X-Real-IP";
        private const string PublicPeer = "203.0.113.7";

        public NonPublicAndTrustedProxyTests()
        {
            Reset();
        }

        /// <summary>
        /// Registering an IPv4 range and a Cloudflare IPv6 range leaves exactly two networks configured that contain
        /// addresses from inside each range and exclude an outside public address. It proves the registration really
        /// reaches the resolver and that nearby addresses are not swept in, because trusting too wide a range would
        /// let any client in it forge a forwarding header and pick its own identity.
        /// </summary>
        [Fact]
        public void AddTrustedProxies_ConfiguresTheNetworks()
        {
            new ServiceCollection().AddTrustedProxies("10.0.0.0/8", "2400:cb00::/32");

            IpNetworkList? current = TrustedProxySetting.Current;
            Assert.NotNull(current);
            Assert.Equal(2, current.Count);
            Assert.True(current.Contains(IPAddress.Parse("10.1.2.3")));
            Assert.True(current.Contains(IPAddress.Parse("2400:cb00::1")));
            Assert.False(current.Contains(IPAddress.Parse("198.51.100.9")));
        }

        /// <summary>
        /// An empty list of proxies registers successfully, returns the same service collection, and produces a
        /// configured setting that trusts no address at all. The distinction matters: "configured with nothing" must
        /// differ from "never configured", otherwise an operator who deliberately trusts no proxy could fall back to
        /// a default that does trust one, and forged forwarding headers would be believed again.
        /// </summary>
        [Fact]
        public void AddTrustedProxies_EmptyListTrustsNoProxyButIsStillConfigured()
        {
            ServiceCollection services = new ServiceCollection();

            Assert.Same(services, services.AddTrustedProxies());

            IpNetworkList? current = TrustedProxySetting.Current;
            Assert.NotNull(current);
            Assert.Equal(0, current.Count);
            Assert.False(current.Contains(IPAddress.Parse("10.0.0.1")));
            Assert.False(current.Contains(IPAddress.Parse("203.0.113.7")));
        }

        /// <summary>
        /// Registering trusted proxies with a missing service collection or a missing network list is rejected with an
        /// argument error, and the process-wide setting is left untouched. Bad wiring is normally a start-up mistake,
        /// so failing immediately tells the operator instead of silently trusting nobody, or worse, throwing on the
        /// first request once the site is already serving visitors.
        /// </summary>
        [Fact]
        public void AddTrustedProxies_RejectsNullServicesAndNullList()
        {
            ServiceCollection services = new ServiceCollection();

            Assert.Throws<ArgumentNullException>(() => NullArgument.Of<IServiceCollection>().AddTrustedProxies("10.0.0.0/8"));
            Assert.Throws<ArgumentNullException>(() => services.AddTrustedProxies(NullArgument.Of<string[]>()));

            Assert.Null(TrustedProxySetting.Current);
        }

        /// <summary>
        /// A missing list, an unparseable network, and a subnet written without its prefix length are all rejected,
        /// and the previously valid trusted-proxy setting survives intact. A half-applied configuration would be the
        /// dangerous outcome: the site would quietly trust the wrong proxies, so any caller could pick its own client
        /// address and evade every ban and rate limit the package enforces.
        /// </summary>
        [Fact]
        public void Configure_RejectsNullAndMalformedEntriesAndKeepsThePreviousSetting()
        {
            TrustedProxySetting.Configure(new string[] { "10.0.0.0/8" });

            Assert.Throws<ArgumentNullException>(() => TrustedProxySetting.Configure(NullArgument.Of<IEnumerable<string>>()));
            Assert.Throws<FormatException>(() => TrustedProxySetting.Configure(new string[] { "10.0.0.0/8", "not-a-network" }));
            Assert.Throws<FormatException>(() => new ServiceCollection().AddTrustedProxies("10.1"));

            IpNetworkList? current = TrustedProxySetting.Current;
            Assert.NotNull(current);
            Assert.Equal(1, current.Count);
            Assert.True(current.Contains(IPAddress.Parse("10.1.2.3")));
        }

        public void Dispose()
        {
            Reset();
        }

        /// <summary>
        /// Reading the client from a named header that claims a private or carrier-grade NAT address returns the
        /// connection's peer instead and logs a single warning quoting the header name and the claimed value. Builds
        /// that resolve the client themselves need the same guard, or one spoofed header would let a caller appear as
        /// internal infrastructure and escape the bans and limits applied to their real address.
        /// </summary>
        [Theory]
        [InlineData("10.0.0.5")]
        [InlineData("100.64.0.9")]
        public void ResolveFromHeader_NonPublicHeader_LogsWarningAndUsesThePeer(string claimed)
        {
            string path = "/non-public-header-" + Guid.NewGuid().ToString("N");

            IPAddress? resolved = ClientIpResolver.ResolveFromHeader(Make(PublicPeer, null, claimed, path), Header);

            Assert.NotNull(resolved);
            Assert.Equal(PublicPeer, resolved.ToString());
            LogMessage warning = Assert.Single(LogsFor(path));
            Assert.Equal(MessageType.Warning, warning.messageType);
            Assert.Contains(Header, warning.Message);
            Assert.Contains("claims a loopback or private address", warning.Message);
            Assert.Contains(claimed, warning.Message);
        }

        /// <summary>
        /// A forwarded-for header claiming loopback, a private address, or a carrier-grade NAT address is ignored in
        /// favour of the real peer, and exactly one warning is logged naming the raw header value and calling it a
        /// possible spoofing attempt; the next identical request in the same window is answered from the peer with no
        /// second warning. Operators therefore learn that someone is probing without their log filling up, and the
        /// claimed address never becomes the identity used for a ban.
        /// </summary>
        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("10.0.0.5")]
        [InlineData("100.64.0.9")]
        public void SpoofedForwardedFor_LogsOneWarningNamingTheRawHeaderValue(string forwarded)
        {
            string path = "/spoofed-xff-" + Guid.NewGuid().ToString("N");

            Assert.Equal(PublicPeer, ApiUtility.GetClientPublicIPAddress(Make(PublicPeer, forwarded, null, path)));

            LogMessage warning = Assert.Single(LogsFor(path));
            Assert.Equal(MessageType.Warning, warning.messageType);
            Assert.Contains("X-Forwarded-For claims a loopback or private address", warning.Message);
            Assert.DoesNotContain(forwarded, warning.Message);
            Assert.Contains(AddressLog.ForLog(forwarded), warning.Message);
            Assert.Contains("Possible spoofing probe", warning.Message);

            // The next request in the same window is still answered from the peer but its warning is held back.
            Assert.Equal(PublicPeer, ApiUtility.GetClientPublicIPAddress(Make(PublicPeer, forwarded, null, path)));
            Assert.Single(LogsFor(path));
        }

        // The buffer is process-wide and other test classes write to it in parallel, so only lines naming this
        // request's unique path are asserted on.
        private static List<LogMessage> LogsFor(string path)
        {
            return IPBlacklistMiddleware.GetLogs().Where(l => l.Message != null && l.Message.Contains(path, StringComparison.Ordinal)).ToList();
        }

        private static DefaultHttpContext Make(string peer, string? forwarded, string? realIp, string path)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = path;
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
            ApiUtility.SpoofedHeaderThrottle.Reset();
            IPBlacklistMiddleware.ClearLogs();
        }
    }
}
