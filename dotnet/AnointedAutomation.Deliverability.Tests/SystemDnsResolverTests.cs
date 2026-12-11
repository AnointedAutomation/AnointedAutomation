// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #837: the default resolver rejects invalid arguments before it opens a socket, so every test here runs
    /// without network access.
    /// </summary>
    public class SystemDnsResolverTests
    {
        /// <summary>Proves a timeout of zero is rejected, because a query with no time limit could hang forever.</summary>
        [Fact]
        public void Constructor_ZeroTimeout_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SystemDnsResolver(0));
        }

        /// <summary>Proves an empty name is rejected instead of being sent to the nameserver.</summary>
        [Fact]
        public async Task QueryTxt_EmptyName_Throws()
        {
            SystemDnsResolver resolver = new SystemDnsResolver(1000);

            await Assert.ThrowsAsync<ArgumentException>(() => resolver.QueryTxtAsync(" "));
        }

        /// <summary>Proves a PTR query for a value that is not an address is rejected before any lookup.</summary>
        [Fact]
        public async Task QueryPtr_NotAnAddress_Throws()
        {
            SystemDnsResolver resolver = new SystemDnsResolver(1000);

            await Assert.ThrowsAsync<ArgumentException>(() => resolver.QueryPtrAsync("not-an-address"));
        }

        /// <summary>Proves a PTR query for a real address is accepted and starts a reverse lookup, which this test cancels.</summary>
        [Fact]
        public async Task QueryPtr_ValidAddress_IsCancelled()
        {
            SystemDnsResolver resolver = new SystemDnsResolver(1000);
            using System.Threading.CancellationTokenSource source = new System.Threading.CancellationTokenSource();
            source.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => resolver.QueryPtrAsync("192.0.2.10", source.Token));
        }
    }
}
