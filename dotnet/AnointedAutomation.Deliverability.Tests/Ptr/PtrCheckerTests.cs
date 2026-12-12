// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using AnointedAutomation.Deliverability.Ptr;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #842: the forward-confirmed reverse DNS check, answered by the fake resolver so no test touches the
    /// network.
    /// </summary>
    public class PtrCheckerTests
    {
        /// <summary>Proves an address whose PTR name resolves back to it passes with no finding.</summary>
        [Fact]
        public async Task ForwardConfirmed_NoFindings()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("PTR", "192.0.2.10", Ok("mail.example.com."));
            resolver.Set("A", "mail.example.com", Ok("192.0.2.10"));

            PtrResult result = await PtrChecker.CheckAsync(Addresses("192.0.2.10"), resolver);

            Assert.Empty(result.Findings);
            Assert.Single(result.Ips);
            Assert.Equal("mail.example.com", result.Ips[0].PtrName);
            Assert.True(result.Ips[0].ForwardConfirmed);
        }

        /// <summary>Proves an address with no PTR record is a ptr.missing error and names no PTR name.</summary>
        [Fact]
        public async Task NoPtr_Missing()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            PtrResult result = await PtrChecker.CheckAsync(Addresses("192.0.2.10"), resolver);

            DeliverabilityFinding finding = Assert.Single(result.Findings);
            Assert.Equal("ptr.missing", finding.Code);
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.Null(result.Ips[0].PtrName);
            Assert.False(result.Ips[0].ForwardConfirmed);
        }

        /// <summary>Proves a PTR name that resolves to another address is a ptr.not-forward-confirmed error.</summary>
        [Fact]
        public async Task PtrNameResolvesElsewhere_NotForwardConfirmed()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("PTR", "192.0.2.10", Ok("mail.example.com."));
            resolver.Set("A", "mail.example.com", Ok("192.0.2.99"));

            PtrResult result = await PtrChecker.CheckAsync(Addresses("192.0.2.10"), resolver);

            DeliverabilityFinding finding = Assert.Single(result.Findings);
            Assert.Equal("ptr.not-forward-confirmed", finding.Code);
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.Equal("mail.example.com", result.Ips[0].PtrName);
            Assert.False(result.Ips[0].ForwardConfirmed);
        }

        /// <summary>Proves every PTR name is forward-checked: the second name confirms when the first does not.</summary>
        [Fact]
        public async Task SecondPtrNameConfirms_NoFindings()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("PTR", "192.0.2.10", Ok("old.example.com.", "mail.example.com."));
            resolver.Set("A", "old.example.com", Ok("192.0.2.99"));
            resolver.Set("A", "mail.example.com", Ok("192.0.2.10"));

            PtrResult result = await PtrChecker.CheckAsync(Addresses("192.0.2.10"), resolver);

            Assert.Empty(result.Findings);
            Assert.Equal("old.example.com", result.Ips[0].PtrName);
            Assert.True(result.Ips[0].ForwardConfirmed);
        }

        /// <summary>Proves the finding names every PTR name when none of them resolves back to the address.</summary>
        [Fact]
        public async Task NoPtrNameConfirms_NamesEveryName()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("PTR", "192.0.2.10", Ok("one.example.com.", "two.example.com."));
            resolver.Set("A", "one.example.com", Ok("192.0.2.98"));
            resolver.Set("A", "two.example.com", Ok("192.0.2.99"));

            PtrResult result = await PtrChecker.CheckAsync(Addresses("192.0.2.10"), resolver);

            DeliverabilityFinding finding = Assert.Single(result.Findings);
            Assert.Equal("ptr.not-forward-confirmed", finding.Code);
            Assert.Contains("one.example.com", finding.Message, StringComparison.Ordinal);
            Assert.Contains("two.example.com", finding.Message, StringComparison.Ordinal);
            Assert.False(result.Ips[0].ForwardConfirmed);
        }

        /// <summary>Proves an empty address list fails fast, because an unchecked list is not a pass.</summary>
        [Fact]
        public async Task EmptyList_Throws()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            await Assert.ThrowsAsync<ArgumentException>(
                () => PtrChecker.CheckAsync(Array.Empty<IPAddress>(), resolver));
        }

        private static IPAddress[] Addresses(string ip)
        {
            return new IPAddress[] { IPAddress.Parse(ip) };
        }

        private static DnsResult Ok(params string[] records)
        {
            return new DnsResult(DnsStatus.Ok, records);
        }
    }
}
