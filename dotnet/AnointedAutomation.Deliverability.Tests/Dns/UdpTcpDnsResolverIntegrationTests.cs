// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests.Dns
{
    /// <summary>
    /// The one test that talks to a real name server. It is skipped by default because CI has no network, and it is
    /// never part of the normal run.
    /// </summary>
    public class UdpTcpDnsResolverIntegrationTests
    {
        /// <summary>
        /// Proves the real transport and parser agree with a live resolver. Run it by hand on a machine with network:
        /// <c>dotnet test AnointedAutomation.Deliverability.Tests -c Release --filter
        /// "FullyQualifiedName~UdpTcpDnsResolverIntegrationTests"</c>, after changing the Skip to null in a local edit.
        /// </summary>
        [Fact(Skip = "Manual: needs network and a live resolver")]
        public async Task RealLookup()
        {
            IReadOnlyList<IPAddress> system = DnsResolverOptions.FromSystem();
            DnsResolverOptions options = DnsResolverOptions.Recommended(system);
            UdpTcpDnsResolver resolver = new UdpTcpDnsResolver(options);

            DnsResult txt = await resolver.QueryTxtAsync("example.com");
            DnsResult mx = await resolver.QueryMxAsync("example.com");
            DnsResult a = await resolver.QueryAAsync("example.com");

            Assert.Equal(DnsStatus.Ok, txt.Status);
            Assert.Equal(DnsStatus.Ok, a.Status);
            Assert.NotEmpty(txt.Records);
            Assert.Empty(resolver.LastErrors);
            Assert.True(mx.Status == DnsStatus.Ok || mx.Status == DnsStatus.NoData);
        }
    }
}
