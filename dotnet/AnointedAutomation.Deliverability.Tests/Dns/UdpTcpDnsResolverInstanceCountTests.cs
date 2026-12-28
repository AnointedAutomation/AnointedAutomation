// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests.Dns
{
    /// <summary>
    /// Covers #846: the process-wide resolver construction counter. The class sits in the non-parallel parity
    /// collection, because other collections build resolvers at the same time and a before-and-after assert on a
    /// shared counter is only safe when no other test runs.
    /// </summary>
    [Collection(ParityCollectionDefinition.Name)]
    public class UdpTcpDnsResolverInstanceCountTests
    {
        /// <summary>
        /// Proves constructing a resolver counts it, which is how the parity fixtures prove they never build the
        /// production resolver.
        /// </summary>
        [Fact]
        public void Constructor_CountsInstances()
        {
            int before = UdpTcpDnsResolver.InstanceCount;
            List<IPAddress> servers = new List<IPAddress> { IPAddress.Parse("192.0.2.1") };
            DnsResolverOptions options = new DnsResolverOptions(servers, TimeSpan.FromMilliseconds(500), 1, 4);

            UdpTcpDnsResolver resolver = new UdpTcpDnsResolver(options, new NoAnswerTransport(), () => 0x1234);

            Assert.Equal(before + 1, UdpTcpDnsResolver.InstanceCount);
            Assert.NotNull(resolver);
        }

        /// <summary>Answers nothing, so a test can build a resolver without a socket.</summary>
        private sealed class NoAnswerTransport : IDnsTransport
        {

            public Task<byte[]?> SendTcpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct)
            {
                return Task.FromResult<byte[]?>(null);
            }
            public Task<byte[]?> SendUdpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct)
            {
                return SendTcpAsync(server, query, timeout, ct);
            }
        }
    }
}
