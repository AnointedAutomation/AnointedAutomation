// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dkim;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #839: the DKIM selector check per RFC 6376, answered by the fake resolver so no test touches the network.
    /// </summary>
    public class DkimCheckerTests
    {
        /// <summary>Proves a 2048-bit rsa key record is read as 2048 bits and reports nothing.</summary>
        [Fact]
        public async Task Rsa2048_NoFindings()
        {
            FakeDnsResolver resolver = ResolverWith(DkimFixtures.Rsa2048);
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Empty(result.Findings);
            Assert.Single(result.Selectors);
            Assert.True(result.Selectors[0].Found);
            Assert.Equal("rsa", result.Selectors[0].KeyType);
            Assert.Equal(2048, result.Selectors[0].KeyBits);
        }

        /// <summary>Proves a 1024-bit rsa key is accepted with an info finding, because 2048 is the recommendation.</summary>
        [Fact]
        public async Task Rsa1024_KeyShortInfo()
        {
            FakeDnsResolver resolver = ResolverWith(DkimFixtures.Rsa1024);
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            DeliverabilityFinding finding = Required(result, "dkim.key-short");
            Assert.Equal(DeliverabilitySeverity.Info, finding.Severity);
            Assert.Equal(1024, result.Selectors[0].KeyBits);
            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
        }

        /// <summary>Proves a 512-bit rsa key is an error, because receivers reject keys under 1024 bits.</summary>
        [Fact]
        public async Task Rsa512_KeyTooShortError()
        {
            FakeDnsResolver resolver = ResolverWith(DkimFixtures.Rsa512);
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "dkim.key-too-short").Severity);
            Assert.Equal(512, result.Selectors[0].KeyBits);
        }

        /// <summary>Proves an empty p= is read as a revoked key, and no key length is invented for it.</summary>
        [Fact]
        public async Task EmptyP_RevokedWarning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", Txt("v=DKIM1; k=rsa; p="));
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            DeliverabilityFinding finding = Required(result, "dkim.key-revoked");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
            Assert.True(result.Selectors[0].Revoked);
            Assert.Null(result.Selectors[0].KeyBits);
        }

        /// <summary>Proves t=y is a test-mode warning and does not hide the valid key.</summary>
        [Fact]
        public async Task TestFlag_TestModeWarning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", Txt("v=DKIM1; k=rsa; t=y:s; p=" + DkimFixtures.Rsa2048));
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Equal(DeliverabilitySeverity.Warning, Required(result, "dkim.test-mode").Severity);
            Assert.True(result.Selectors[0].TestMode);
            Assert.Equal(2048, result.Selectors[0].KeyBits);
        }

        /// <summary>Proves a 32-byte ed25519 key is read as a 256-bit key with no findings.</summary>
        [Fact]
        public async Task Ed25519_32Bytes_NoFindings()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", Txt("v=DKIM1; k=ed25519; p=" + DkimFixtures.Ed25519));
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Empty(result.Findings);
            Assert.Equal("ed25519", result.Selectors[0].KeyType);
            Assert.Equal(256, result.Selectors[0].KeyBits);
        }

        /// <summary>Proves a p= that is not base64 is a syntax error, not a guess at a key.</summary>
        [Fact]
        public async Task BadBase64_SyntaxError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", Txt("v=DKIM1; k=rsa; p=" + DkimFixtures.BadBase64));
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "dkim.syntax").Severity);
            Assert.Null(result.Selectors[0].KeyBits);
        }

        /// <summary>Proves a two-hop CNAME chain is followed to the provider's name before the TXT read.</summary>
        [Fact]
        public async Task CnameChain_Followed()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("CNAME", "q._domainkey.example.com", Dns("a.example.net"));
            resolver.Set("CNAME", "a.example.net", Dns("b.example.net"));
            resolver.Set("TXT", "b.example.net", Txt("v=DKIM1; k=rsa; p=" + DkimFixtures.Rsa2048));

            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.True(result.Selectors[0].Found);
            Assert.Equal(2048, result.Selectors[0].KeyBits);
            Assert.Equal(0, resolver.QueryCount("TXT", "q._domainkey.example.com"));
            Assert.Equal(1, resolver.QueryCount("TXT", "b.example.net"));
        }

        /// <summary>Proves a chain of nine CNAME hops is an error and the ninth name is never queried for TXT.</summary>
        [Fact]
        public async Task CnameNineHops_TooLongError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("CNAME", "q._domainkey.example.com", Dns("h1.example.net"));
            for (int i = 1; i <= 8; i++)
            {
                resolver.Set("CNAME", "h" + i + ".example.net", Dns("h" + (i + 1) + ".example.net"));
            }
            resolver.Set("TXT", "h9.example.net", Txt("v=DKIM1; k=rsa; p=" + DkimFixtures.Rsa2048));

            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "dkim.cname-chain-too-long").Severity);
            Assert.False(result.Selectors[0].Found);
            Assert.Equal(0, resolver.QueryCount("TXT", "h9.example.net"));
        }

        /// <summary>Proves a selector the caller asked for but that has no record is an error and that no key found is an error too.</summary>
        [Fact]
        public async Task RequestedSelectorMissing_Error()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "dkim.selector-missing").Severity);
            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "dkim.none-found").Severity);
            Assert.False(result.Selectors[0].Found);
        }

        /// <summary>Proves an empty selector list fails fast when discovery is off, before any DNS read.</summary>
        [Fact]
        public async Task NoSelectorsNoDiscovery_Throws()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            ArgumentException error = await Assert.ThrowsAsync<ArgumentException>(
                () => DkimChecker.CheckAsync("example.com", Array.Empty<string>(), new DkimCheckOptions(), resolver));

            Assert.Contains("Pass at least one selector", error.Message, StringComparison.Ordinal);
            Assert.Equal(0, resolver.QueryCount("TXT", "selector1._domainkey.example.com"));
        }

        /// <summary>Proves discovery probes the common names, reports the one it finds and does not report the missing ones.</summary>
        [Fact]
        public async Task Discovery_FindsSelector1_IgnoresMissing()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "selector1._domainkey.example.com", Txt("v=DKIM1; k=rsa; p=" + DkimFixtures.Rsa2048));

            DkimResult result = await DkimChecker.CheckAsync(
                "example.com",
                Array.Empty<string>(),
                new DkimCheckOptions { DiscoverCommonSelectors = true },
                resolver);

            Assert.Empty(result.Findings);
            Assert.Equal(DkimChecker.CommonSelectors.Count, result.Selectors.Count);
            DkimSelectorResult selector1 = Selector(result, "selector1");
            Assert.True(selector1.Found);
            Assert.Equal(2048, selector1.KeyBits);
            Assert.False(Selector(result, "default").Found);
        }

        /// <summary>Proves an h= list of only sha1 is a warning under RFC 8301, even when the key itself is valid.</summary>
        [Fact]
        public async Task Sha1Only_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", Txt("v=DKIM1; k=rsa; h=sha1; p=" + DkimFixtures.Rsa2048));
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            DeliverabilityFinding finding = Required(result, "dkim.sha1-only");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
            Assert.Equal("https://www.rfc-editor.org/rfc/rfc8301#section-3.1", finding.DocUrl);
        }

        /// <summary>Proves an unknown k= value is an error and no key length is guessed.</summary>
        [Fact]
        public async Task UnknownKeyType_KeyTypeError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", Txt("v=DKIM1; k=ecdsa; p=" + DkimFixtures.Rsa2048));
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "dkim.key-type").Severity);
            Assert.Equal("ecdsa", result.Selectors[0].KeyType);
            Assert.Null(result.Selectors[0].KeyBits);
        }

        /// <summary>Proves a TIMEOUT answer is a warning naming the name and status, not an exception.</summary>
        [Fact]
        public async Task DnsTimeout_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", new DnsResult(DnsStatus.Timeout, Array.Empty<string>()));
            DkimResult result = await DkimChecker.CheckAsync("example.com", One("q"), new DkimCheckOptions(), resolver);

            DeliverabilityFinding finding = Required(result, "dkim.dns-error");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
            Assert.Contains("Timeout", finding.Message, StringComparison.Ordinal);
        }

        private static FakeDnsResolver ResolverWith(string publicKey)
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "q._domainkey.example.com", Txt("v=DKIM1; k=rsa; p=" + publicKey));
            return resolver;
        }

        private static string[] One(string selector)
        {
            return new string[] { selector };
        }

        private static DnsResult Txt(params string[] records)
        {
            return new DnsResult(DnsStatus.Ok, records);
        }

        private static DnsResult Dns(params string[] records)
        {
            return new DnsResult(DnsStatus.Ok, records);
        }

        private static DkimSelectorResult Selector(DkimResult result, string name)
        {
            for (int i = 0; i < result.Selectors.Count; i++)
            {
                if (string.Equals(result.Selectors[i].Selector, name, StringComparison.Ordinal))
                {
                    return result.Selectors[i];
                }
            }
            throw new InvalidOperationException("No selector result for " + name + ".");
        }

        private static DeliverabilityFinding Required(DkimResult result, string code)
        {
            for (int i = 0; i < result.Findings.Count; i++)
            {
                if (string.Equals(result.Findings[i].Code, code, StringComparison.Ordinal))
                {
                    return result.Findings[i];
                }
            }
            throw new InvalidOperationException("No finding has the code " + code + ".");
        }

        private static int CountOf(DkimResult result, DeliverabilitySeverity severity)
        {
            int count = 0;
            for (int i = 0; i < result.Findings.Count; i++)
            {
                if (result.Findings[i].Severity == severity)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
