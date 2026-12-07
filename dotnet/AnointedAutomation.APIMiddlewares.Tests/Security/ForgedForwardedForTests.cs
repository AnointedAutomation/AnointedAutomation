// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Net;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using Microsoft.AspNetCore.Http;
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
    public class ForgedForwardedForTests : IDisposable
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

        private static void Reset()
        {
            TrustedProxySetting.Reset();
            ClientIpHeaderSetting.Reset();
            ClientIpResolver.HeaderProblemThrottle.Reset();
            APIUtility.MissingIpThrottle.Reset();
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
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

        [Theory]
        [InlineData("8.8.8.8")]
        [InlineData("203.0.113.7")]
        [InlineData("172.32.0.1")]
        [InlineData("2001:4860:4860::8888")]
        public void IsNonPublic_IsFalseForPublicAddresses(string address)
        {
            Assert.False(ClientIpResolver.IsNonPublic(IPAddress.Parse(address)));
        }

        [Theory]
        [InlineData("100.64.0.1", true)]
        [InlineData("100.127.255.255", true)]
        [InlineData("100.63.255.255", false)]
        [InlineData("100.128.0.0", false)]
        public void IsNonPublic_CoversTheSharedAddressSpace100_64_0_0_10(string address, bool expected)
        {
            Assert.Equal(expected, ClientIpResolver.IsNonPublic(IPAddress.Parse(address)));
        }

        [Fact]
        public void ForgedLoopbackForwardedForIsIgnoredWithoutTrustedProxies()
        {
            DefaultHttpContext context = Make(PublicPeer, "127.0.0.1", null);

            Assert.Equal(PublicPeer, APIUtility.GetClientPublicIPAddress(context));
        }

        [Fact]
        public void ForgedPublicForwardedForIsIgnoredWithoutTrustedProxies()
        {
            DefaultHttpContext context = Make(PublicPeer, "8.8.8.8", null);

            Assert.Equal(PublicPeer, APIUtility.GetClientPublicIPAddress(context));
        }

        [Fact]
        public void TrustedProxyUsesTheRightMostUntrustedHop()
        {
            TrustedProxySetting.Configure(new string[] { "10.0.0.0/8" });
            DefaultHttpContext context = Make("10.0.0.2", "198.51.100.10, 203.0.113.9", null);

            Assert.Equal("203.0.113.9", APIUtility.GetClientPublicIPAddress(context));
        }

        [Fact]
        public void TrustedProxyForwardingLoopbackResolvesToTheUnknownAddress()
        {
            TrustedProxySetting.Configure(new string[] { "10.0.0.0/8" });
            DefaultHttpContext context = Make("10.0.0.2", "127.0.0.1", null);

            Assert.Equal("198.51.100.255", APIUtility.GetClientPublicIPAddress(context));
        }

        [Fact]
        public void RegisteredHeaderIsStillUsed()
        {
            ClientIpHeaderSetting.Configure(Header);
            DefaultHttpContext context = Make("10.0.0.2", null, "203.0.113.20");

            Assert.Equal("203.0.113.20", APIUtility.GetClientPublicIPAddress(context));
        }

        [Fact]
        public void RegisteredHeaderClaimingLoopbackFallsBackToThePeer()
        {
            ClientIpHeaderSetting.Configure(Header);
            DefaultHttpContext context = Make(PublicPeer, null, "127.0.0.1");

            Assert.Equal(PublicPeer, APIUtility.GetClientPublicIPAddress(context));
        }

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

        [Fact]
        public void PublicAddressesAreStillBanned()
        {
            IPBlacklist.AddBannedIP("203.0.113.50", "test");

            Assert.True(IPBlacklist.IsIPBlocked("203.0.113.50"));
        }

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
    }
}
