// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Checks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #837: an audit sends one query per name and type, so a repeated include never costs a second lookup.
    /// </summary>
    public class CachingDnsResolverTests
    {
        /// <summary>Proves two identical TXT questions reach the resolver once.</summary>
        [Fact]
        public async Task QueryTxt_Twice_CallsTheInnerResolverOnce()
        {
            FakeDnsResolver inner = new FakeDnsResolver();
            inner.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 -all"));
            CachingDnsResolver cache = new CachingDnsResolver(inner);

            await cache.QueryTxtAsync("example.com");
            await cache.QueryTxtAsync("example.com");

            Assert.Equal(1, inner.QueryCount("TXT", "example.com"));
        }

        /// <summary>Proves the case and trailing-dot spellings of one name share the answer.</summary>
        [Fact]
        public async Task QueryTxt_NameVariants_CallTheInnerResolverOnce()
        {
            FakeDnsResolver inner = new FakeDnsResolver();
            inner.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 -all"));
            CachingDnsResolver cache = new CachingDnsResolver(inner);

            await cache.QueryTxtAsync("EXAMPLE.com");
            await cache.QueryTxtAsync("example.com.");

            Assert.Equal(1, inner.QueryCount("TXT", "example.com"));
        }

        /// <summary>Proves a duplicated SPF include is looked up once for the whole audit.</summary>
        [Fact]
        public async Task Audit_DuplicateInclude_QueriesOnce()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 include:_spf.example.net include:_spf.example.net -all"));
            resolver.Set("TXT", "_spf.example.net", TestFixtures.Txt("v=spf1 ip4:192.0.2.10 -all"));

            DeliverabilityAuditOptions options = new DeliverabilityAuditOptions(
                new System.Collections.Generic.List<string> { "selector1" },
                null,
                null,
                null);

            await DeliverabilityAudit.AuditAsync("example.com", options, resolver);

            Assert.Equal(1, resolver.QueryCount("TXT", "_spf.example.net"));
        }

        /// <summary>Proves a missing resolver is rejected instead of being dereferenced.</summary>
        [Fact]
        public void Constructor_Null_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => new CachingDnsResolver(null!));
        }
    }
}
