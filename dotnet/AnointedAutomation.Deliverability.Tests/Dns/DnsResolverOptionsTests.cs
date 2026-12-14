// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests.Dns
{
    /// <summary>
    /// Covers #837: the resolver options have no hidden default, so an empty name server list and an out-of-range value
    /// are argument errors, while <see cref="DnsResolverOptions.Recommended"/> states the recommended values.
    /// </summary>
    public class DnsResolverOptionsTests
    {
        /// <summary>Proves a zero timeout is refused, so a query can never be given no time at all.</summary>
        [Fact]
        public void ZeroTimeout_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Options(TimeSpan.Zero, 1, 8));
        }

        /// <summary>Proves an empty name server list is refused: there is no baked-in public server to fall back to.</summary>
        [Fact]
        public void EmptyNameservers_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DnsResolverOptions(new List<IPAddress>(), TimeSpan.FromSeconds(5), 1, 8));
        }

        /// <summary>Proves a retry count above the documented bound is refused instead of quietly clamped.</summary>
        [Fact]
        public void TooManyRetries_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Options(TimeSpan.FromSeconds(5), 4, 8));
        }

        /// <summary>Proves the recommended values are the ones the issue fixes, so a caller that picks them knows them.</summary>
        [Fact]
        public void Recommended_UsesDocumentedValues()
        {
            DnsResolverOptions options = DnsResolverOptions.Recommended(new List<IPAddress> { IPAddress.Parse("192.0.2.1") });

            Assert.Equal(TimeSpan.FromSeconds(5), options.QueryTimeout);
            Assert.Equal(1, options.Retries);
            Assert.Equal(8, options.MaxConcurrency);
            Assert.Single(options.Nameservers);
        }

        private static DnsResolverOptions Options(TimeSpan timeout, int retries, int concurrency)
        {
            return new DnsResolverOptions(new List<IPAddress> { IPAddress.Parse("192.0.2.1") }, timeout, retries, concurrency);
        }
    }
}
