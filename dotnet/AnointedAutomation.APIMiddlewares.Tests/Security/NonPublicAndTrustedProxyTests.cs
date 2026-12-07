// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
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
    public class NonPublicAndTrustedProxyTests : IDisposable
    {
        private const string Header = "X-Real-IP";
        private const string PublicPeer = "203.0.113.7";

        public NonPublicAndTrustedProxyTests()
        {
            Reset();
        }

        public void Dispose()
        {
            Reset();
        }

        private static void Reset()
        {
            TrustedProxySetting.Reset();
            ClientIpHeaderSetting.Reset();
            ClientIpResolver.HeaderProblemThrottle.Reset();
            APIUtility.MissingIpThrottle.Reset();
            APIUtility.SpoofedHeaderThrottle.Reset();
            IPBlacklistMiddleware.ClearLogs();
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

        // The buffer is process-wide and other test classes write to it in parallel, so only lines naming this
        // request's unique path are asserted on.
        private static List<LogMessage> LogsFor(string path)
        {
            return IPBlacklistMiddleware.GetLogs().Where(l => l.Message != null && l.Message.Contains(path, StringComparison.Ordinal)).ToList();
        }

        [Fact]
        public void AddTrustedProxies_RejectsNullServicesAndNullList()
        {
            ServiceCollection services = new ServiceCollection();

            Assert.Throws<ArgumentNullException>(() => NullArgument.Of<IServiceCollection>().AddTrustedProxies("10.0.0.0/8"));
            Assert.Throws<ArgumentNullException>(() => services.AddTrustedProxies(NullArgument.Of<string[]>()));

            Assert.Null(TrustedProxySetting.Current);
        }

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

        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("10.0.0.5")]
        [InlineData("100.64.0.9")]
        public void SpoofedForwardedFor_LogsOneWarningNamingTheRawHeaderValue(string forwarded)
        {
            string path = "/spoofed-xff-" + Guid.NewGuid().ToString("N");

            Assert.Equal(PublicPeer, APIUtility.GetClientPublicIPAddress(Make(PublicPeer, forwarded, null, path)));

            LogMessage warning = Assert.Single(LogsFor(path));
            Assert.Equal(MessageType.Warning, warning.messageType);
            Assert.Contains("X-Forwarded-For claims a loopback or private address", warning.Message);
            Assert.Contains(forwarded, warning.Message);
            Assert.Contains("Possible spoofing probe", warning.Message);

            // The next request in the same window is still answered from the peer but its warning is held back.
            Assert.Equal(PublicPeer, APIUtility.GetClientPublicIPAddress(Make(PublicPeer, forwarded, null, path)));
            Assert.Single(LogsFor(path));
        }

        [Theory]
        [InlineData("10.0.0.5")]
        [InlineData("100.64.0.9")]
        public void ResolveFromHeader_NonPublicHeader_LogsWarningAndUsesThePeer(string claimed)
        {
            string path = "/non-public-header-" + Guid.NewGuid().ToString("N");

            IPAddress? resolved = ClientIpResolver.ResolveFromHeader(Make(PublicPeer, null, claimed, path), Header);

            Assert.Equal(PublicPeer, resolved?.ToString());
            LogMessage warning = Assert.Single(LogsFor(path));
            Assert.Equal(MessageType.Warning, warning.messageType);
            Assert.Contains(Header, warning.Message);
            Assert.Contains("claims a loopback or private address", warning.Message);
            Assert.Contains(claimed, warning.Message);
        }
    }
}
