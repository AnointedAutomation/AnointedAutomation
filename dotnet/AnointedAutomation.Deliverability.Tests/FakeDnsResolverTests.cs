// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #836: every network read goes through <see cref="IDnsResolver"/>, so a test asks the
    /// <see cref="FakeDnsResolver"/> and never touches DNS.
    /// </summary>
    public class FakeDnsResolverTests
    {
        /// <summary>Proves a name with no answer set reads as NxDomain, not as an empty successful answer.</summary>
        [Fact]
        public async Task UnsetName_ReturnsNxDomain()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            DnsResult result = await resolver.QueryTxtAsync("missing.example.com");

            Assert.Equal(DnsStatus.NxDomain, result.Status);
            Assert.Empty(result.Records);
        }

        /// <summary>Proves a name written with or without its trailing dot is the same name.</summary>
        [Fact]
        public async Task TrailingDot_MatchesSameName()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            List<string> records = new List<string>();
            records.Add("v=spf1 -all");
            resolver.Set("TXT", "example.com", new DnsResult(DnsStatus.Ok, records));

            DnsResult result = await resolver.QueryTxtAsync("Example.COM.");

            Assert.Equal(DnsStatus.Ok, result.Status);
            Assert.Equal("v=spf1 -all", Assert.Single(result.Records));
        }

        /// <summary>Proves every query method answers from the table set for its own record type.</summary>
        [Fact]
        public async Task EveryType_AnswersFromItsOwnTable()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("A", "example.com", Ok("192.0.2.10"));
            resolver.Set("AAAA", "example.com", Ok("2001:db8::10"));
            resolver.Set("MX", "example.com", Ok("10 mail.example.com"));
            resolver.Set("PTR", "192.0.2.10", Ok("mail.example.com"));
            resolver.Set("CNAME", "selector1._domainkey.example.com", Ok("selector1.example.com"));

            Assert.Equal("192.0.2.10", Assert.Single((await resolver.QueryAAsync("example.com")).Records));
            Assert.Equal("2001:db8::10", Assert.Single((await resolver.QueryAaaaAsync("example.com")).Records));
            Assert.Equal("10 mail.example.com", Assert.Single((await resolver.QueryMxAsync("example.com")).Records));
            Assert.Equal("mail.example.com", Assert.Single((await resolver.QueryPtrAsync("192.0.2.10")).Records));
            Assert.Equal(
                "selector1.example.com",
                Assert.Single((await resolver.QueryCnameAsync("selector1._domainkey.example.com")).Records));
        }

        /// <summary>Proves the resolver counts each query, so a test can prove a lookup was not repeated.</summary>
        [Fact]
        public async Task QueryCount_CountsQueries()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Ok("v=spf1 -all"));

            await resolver.QueryTxtAsync("example.com");
            await resolver.QueryTxtAsync("example.com.");
            await resolver.QueryMxAsync("example.com");

            Assert.Equal(2, resolver.QueryCount("TXT", "example.com"));
            Assert.Equal(1, resolver.QueryCount("MX", "example.com"));
            Assert.Equal(0, resolver.QueryCount("CNAME", "example.com"));
        }

        private static DnsResult Ok(string record)
        {
            List<string> records = new List<string>();
            records.Add(record);
            return new DnsResult(DnsStatus.Ok, records);
        }
    }
}
