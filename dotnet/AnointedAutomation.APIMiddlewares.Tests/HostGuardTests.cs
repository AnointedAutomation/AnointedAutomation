// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.Shared;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>
    /// The one host guard shared (as a linked source file) by APIMiddlewares and SEO: which addresses and names are
    /// refused, and how a resolver answer is judged.
    /// </summary>
    public sealed class HostGuardTests
    {
        [Theory]
        [InlineData("0.0.0.0")]
        [InlineData("10.1.2.3")]
        [InlineData("127.0.0.1")]
        [InlineData("100.64.0.1")]
        [InlineData("169.254.169.254")]
        [InlineData("172.16.0.1")]
        [InlineData("192.168.1.1")]
        [InlineData("192.0.0.1")]
        [InlineData("192.0.2.1")]
        [InlineData("192.88.99.1")]
        [InlineData("198.18.0.1")]
        [InlineData("198.51.100.1")]
        [InlineData("203.0.113.1")]
        [InlineData("224.0.0.1")]
        [InlineData("255.255.255.255")]
        [InlineData("::")]
        [InlineData("::1")]
        [InlineData("::ffff:127.0.0.1")]
        [InlineData("::10.0.0.1")]
        [InlineData("64:ff9b::a00:1")]
        [InlineData("64:ff9b:1::1")]
        [InlineData("2002:a00:1::1")]
        [InlineData("2001::1")]
        [InlineData("2001:db8::1")]
        [InlineData("100::1")]
        [InlineData("fc00::1")]
        [InlineData("fd12:3456::1")]
        [InlineData("fe80::1")]
        [InlineData("fec0::1")]
        [InlineData("ff02::1")]
        public void NonPublicAddressesAreBlocked(string address)
        {
            Assert.True(HostGuard.IsBlockedAddress(IPAddress.Parse(address)));
        }

        [Theory]
        [InlineData("93.184.216.34")]
        [InlineData("8.8.8.8")]
        [InlineData("172.32.0.1")]
        [InlineData("::ffff:8.8.8.8")]
        [InlineData("64:ff9b::808:808")]
        [InlineData("2002:808:808::1")]
        [InlineData("2606:4700:4700::1111")]
        public void PublicAddressesPass(string address)
        {
            Assert.False(HostGuard.IsBlockedAddress(IPAddress.Parse(address)));
        }

        [Theory]
        [InlineData("localhost")]
        [InlineData("LOCALHOST.")]
        [InlineData("metadata")]
        [InlineData("db.internal")]
        [InlineData("printer.local")]
        [InlineData("nas.home.arpa")]
        [InlineData("router.lan")]
        [InlineData("app.localhost")]
        public void LocalNamesAreBlocked(string host)
        {
            Assert.True(HostGuard.IsBlockedHostName(host));
        }

        [Fact]
        public void PublicNamePasses()
        {
            Assert.False(HostGuard.IsBlockedHostName("shop.example.com"));
        }

        [Fact]
        public async Task OnePrivateAnswerBlocksTheName()
        {
            HttpRequestException ex = await Assert.ThrowsAsync<HttpRequestException>(() => HostGuard.ResolveAsync(
                "mixed.example",
                false,
                (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new IPAddress[] { IPAddress.Parse("93.184.216.34"), IPAddress.Parse("10.0.0.1") }),
                CancellationToken.None));

            Assert.Contains("non-public", ex.Message, System.StringComparison.Ordinal);
        }

        [Fact]
        public async Task ResolverFailureIsARefusal()
        {
            HttpRequestException ex = await Assert.ThrowsAsync<HttpRequestException>(() => HostGuard.ResolveAsync(
                "down.example",
                false,
                (_, _) => throw new SocketException(11001),
                CancellationToken.None));

            Assert.IsType<SocketException>(ex.InnerException);
        }

        [Fact]
        public async Task PublicAnswersAreReturnedAndPrivateAllowedWhenOptedIn()
        {
            IReadOnlyList<IPAddress> addresses = await HostGuard.ResolveAsync(
                "public.example",
                false,
                (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new IPAddress[] { IPAddress.Parse("93.184.216.34") }),
                CancellationToken.None);
            IReadOnlyList<IPAddress> loopback = await HostGuard.ResolveAsync("[::1]", true, null, CancellationToken.None);

            Assert.Single(addresses);
            Assert.Equal(IPAddress.IPv6Loopback, loopback[0]);
        }

        [Fact]
        public async Task GuardedHandlerRefusesAPrivateTargetAtConnectTime()
        {
            using HttpClient client = new HttpClient(HostGuard.CreateHandler(false, null, null));

            await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("http://127.0.0.1:9/"));
        }

        [Fact]
        public async Task ConnectFailure_IsLoggedAtWarning_AndTheEntryIsHandedToTheCallback()
        {
            TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int closedPort = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            List<LogMessage> handed = new List<LogMessage>();
            using HttpClient client = new HttpClient(HostGuard.CreateHandler(true, null, handed.Add));

            await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("http://127.0.0.1:" + closedPort + "/"));

            Assert.Single(handed);
            Assert.Equal(MessageType.Warning, handed[0].messageType);
            Assert.Contains("Could not connect to host 127.0.0.1", handed[0].Message);
            Assert.Equal("System.Net.Sockets.SocketException", handed[0].ExceptionType);
        }

        [Fact]
        public async Task UnresolvableHost_IsLoggedAtWarningBeforeItIsRefused()
        {
            using LogStoreCapture capture = LogStoreCapture.Start();

            await Assert.ThrowsAsync<HttpRequestException>(() => HostGuard.ResolveAsync("no-such-host.invalid", false, (host, token) => throw new SocketException(11001), CancellationToken.None));

            Assert.True(capture.Contains(MessageType.Warning, "The host no-such-host.invalid could not be resolved"));
        }
    }
}
