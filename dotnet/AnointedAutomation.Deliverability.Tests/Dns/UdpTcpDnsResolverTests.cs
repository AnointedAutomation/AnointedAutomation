// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests.Dns
{
    /// <summary>
    /// Covers #837: the resolver repeats a truncated answer over TCP, refuses an oversized datagram, reports a timeout
    /// as a status, asks once per name and type, and records a socket failure before it tries the next server. Every
    /// test answers from bytes, so none of them sends a packet.
    /// </summary>
    public class UdpTcpDnsResolverTests
    {
        private const ushort QueryId = 0x1234;

        /// <summary>
        /// Proves a truncated UDP answer is repeated over TCP exactly once and the TCP answer is the one reported
        /// (RFC 1035 section 4.2.1).
        /// </summary>
        [Fact]
        public async Task Truncated_RetriesOverTcp()
        {
            FixtureTransport transport = new FixtureTransport();
            transport.UdpResponse = Fixture("tc-truncated.bin");
            transport.TcpResponse = Fixture("txt-multi-chunk.bin");
            UdpTcpDnsResolver resolver = Resolver(transport, 1, 1);

            DnsResult result = await resolver.QueryTxtAsync("example.com");

            Assert.Equal(DnsStatus.Ok, result.Status);
            Assert.Equal("v=spf1 include:_spf.example.com -all", Assert.Single(result.Records));
            Assert.Equal(1, transport.TcpSends);
        }

        /// <summary>Proves a UDP datagram above the 4096 byte cap is refused instead of parsed.</summary>
        [Fact]
        public async Task OversizedUdp_ReturnsServerFail()
        {
            FixtureTransport transport = new FixtureTransport();
            transport.UdpResponse = new byte[4097];
            UdpTcpDnsResolver resolver = Resolver(transport, 1, 1);

            DnsResult result = await resolver.QueryTxtAsync("example.com");

            Assert.Equal(DnsStatus.ServerFail, result.Status);
            Assert.Empty(result.Records);
        }

        /// <summary>
        /// Proves no answer at all is a timeout status, not an exception, and that the query is sent once per attempt
        /// on every name server (retries + 1 sends here).
        /// </summary>
        [Fact]
        public async Task Timeout_ReturnsTimeoutStatus()
        {
            FixtureTransport transport = new FixtureTransport();
            UdpTcpDnsResolver resolver = Resolver(transport, 2, 1);

            DnsResult result = await resolver.QueryTxtAsync("example.com");

            Assert.Equal(DnsStatus.Timeout, result.Status);
            Assert.Equal(3, transport.UdpSends);
            Assert.Empty(resolver.LastErrors);
        }

        /// <summary>
        /// Proves two concurrent lookups of the same name and type share one query, so a check never asks twice in one
        /// run.
        /// </summary>
        [Fact]
        public async Task SameQueryTwice_SendsOnce()
        {
            FixtureTransport transport = new FixtureTransport();
            transport.UdpResponse = Fixture("txt-multi-chunk.bin");
            transport.Gate = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
            UdpTcpDnsResolver resolver = Resolver(transport, 1, 1);

            Task<DnsResult> first = resolver.QueryTxtAsync("example.com");
            Task<DnsResult> second = resolver.QueryTxtAsync("EXAMPLE.COM.");
            transport.Gate.SetResult(Fixture("txt-multi-chunk.bin"));

            DnsResult firstResult = await first;
            DnsResult secondResult = await second;

            Assert.Equal(DnsStatus.Ok, firstResult.Status);
            Assert.Equal(DnsStatus.Ok, secondResult.Status);
            Assert.Equal(1, transport.UdpSends);
        }

        /// <summary>
        /// Proves a caller that cancels its wait does not poison the per-run cache: a later caller with a live token
        /// still gets the answer, and the shared query is sent once.
        /// </summary>
        [Fact]
        public async Task CanceledCaller_DoesNotPoisonCache()
        {
            FixtureTransport transport = new FixtureTransport();
            transport.Gate = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
            UdpTcpDnsResolver resolver = Resolver(transport, 1, 1);
            using CancellationTokenSource canceled = new CancellationTokenSource();

            Task<DnsResult> first = resolver.QueryTxtAsync("example.com", canceled.Token);
            canceled.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);

            Task<DnsResult> second = resolver.QueryTxtAsync("example.com");
            transport.Gate.SetResult(Fixture("txt-multi-chunk.bin"));

            DnsResult result = await second;

            Assert.Equal(DnsStatus.Ok, result.Status);
            Assert.Equal(1, transport.UdpSends);
        }

        /// <summary>
        /// Proves a socket failure is recorded in <see cref="UdpTcpDnsResolver.LastErrors"/> and the next name server is
        /// asked, so one unreachable server does not fail the lookup.
        /// </summary>
        [Fact]
        public async Task SocketError_RecordsLastError_AndTriesNextServer()
        {
            FixtureTransport transport = new FixtureTransport();
            transport.FailFirstServer = true;
            transport.UdpResponse = Fixture("txt-multi-chunk.bin");
            UdpTcpDnsResolver resolver = Resolver(transport, 1, 2);

            DnsResult result = await resolver.QueryTxtAsync("example.com");

            Assert.Equal(DnsStatus.Ok, result.Status);
            string error = Assert.Single(resolver.LastErrors);
            Assert.Contains("SocketException", error, StringComparison.Ordinal);
            Assert.Equal(2, transport.UdpSends);
        }

        /// <summary>
        /// Proves a parse failure is a ServerFail status and is recorded, so the caller can say why the server's answer
        /// was refused.
        /// </summary>
        [Fact]
        public async Task PointerLoop_ReturnsServerFail()
        {
            FixtureTransport transport = new FixtureTransport();
            transport.UdpResponse = Fixture("pointer-loop.bin");
            UdpTcpDnsResolver resolver = Resolver(transport, 1, 1);

            DnsResult result = await resolver.QueryTxtAsync("example.com");

            Assert.Equal(DnsStatus.ServerFail, result.Status);
            string error = Assert.Single(resolver.LastErrors);
            Assert.Contains("DnsParseException", error, StringComparison.Ordinal);
        }

        /// <summary>Proves an NXDOMAIN answer is a status with no records, not an exception.</summary>
        [Fact]
        public async Task NxDomain_ReturnsNxDomainStatus()
        {
            FixtureTransport transport = new FixtureTransport();
            transport.UdpResponse = Fixture("nxdomain.bin");
            UdpTcpDnsResolver resolver = Resolver(transport, 1, 1);

            DnsResult result = await resolver.QueryTxtAsync("example.com");

            Assert.Equal(DnsStatus.NxDomain, result.Status);
            Assert.Empty(result.Records);
        }

        /// <summary>Proves an IPv4 address is reversed into the in-addr.arpa name a PTR query needs.</summary>
        [Fact]
        public void ReverseName_IPv4_ReversesOctets()
        {
            string name = UdpTcpDnsResolver.ReverseName(IPAddress.Parse("192.0.2.10"));

            Assert.Equal("10.2.0.192.in-addr.arpa", name);
        }

        /// <summary>Proves an IPv6 address is reversed into nibbles under ip6.arpa.</summary>
        [Fact]
        public void ReverseName_IPv6_ReversesNibbles()
        {
            string name = UdpTcpDnsResolver.ReverseName(IPAddress.Parse("2001:db8::1"));

            Assert.Equal(
                "1.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.0.8.b.d.0.1.0.0.2.ip6.arpa",
                name);
        }

        /// <summary>
        /// Proves constructing a resolver counts it, which is how the parity fixtures prove they never build the
        /// production resolver.
        /// </summary>
        [Fact]
        public void Constructor_CountsInstances()
        {
            int before = UdpTcpDnsResolver.InstanceCount;
            FixtureTransport transport = new FixtureTransport();

            UdpTcpDnsResolver resolver = Resolver(transport, 1, 1);

            Assert.Equal(before + 1, UdpTcpDnsResolver.InstanceCount);
            Assert.NotNull(resolver);
        }

        private static UdpTcpDnsResolver Resolver(FixtureTransport transport, int retries, int nameservers)
        {
            List<IPAddress> servers = new List<IPAddress>();
            for (int i = 0; i < nameservers; i++)
            {
                servers.Add(IPAddress.Parse("192.0.2." + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            DnsResolverOptions options = new DnsResolverOptions(servers, TimeSpan.FromMilliseconds(500), retries, 4);
            return new UdpTcpDnsResolver(options, transport, () => QueryId);
        }

        private static byte[] Fixture(string fileName)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Dns", "Fixtures", fileName);
            return File.ReadAllBytes(path);
        }

        /// <summary>Answers from bytes: the first server can fail, and a gate can hold an answer back on purpose.</summary>
        private sealed class FixtureTransport : IDnsTransport
        {
            internal byte[]? UdpResponse { get; set; }

            internal byte[]? TcpResponse { get; set; }

            internal bool FailFirstServer { get; set; }

            internal TaskCompletionSource<byte[]?>? Gate { get; set; }

            internal int UdpSends { get; private set; }

            internal int TcpSends { get; private set; }

            public async Task<byte[]?> SendUdpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct)
            {
                UdpSends++;
                if (FailFirstServer && UdpSends == 1)
                {
                    throw new SocketException((int)SocketError.ConnectionRefused);
                }
                if (Gate != null)
                {
                    return await Gate.Task.ConfigureAwait(false);
                }

                return UdpResponse;
            }

            public Task<byte[]?> SendTcpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct)
            {
                TcpSends++;
                return Task.FromResult(TcpResponse);
            }
        }
    }
}
