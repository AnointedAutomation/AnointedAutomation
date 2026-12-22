// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Dns;
using AnointedAutomation.Deliverability.Spf;

namespace DeliverabilityExample
{
    /// <summary>
    /// Runs the SPF and DMARC checks for example.org with no network. The answers are the ones in
    /// <c>dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/dns/spf-missing-includes.json</c>, so the run
    /// prints the same findings on every machine. Run it with <c>dotnet run --project examples/deliverability/dotnet</c>.
    /// </summary>
    internal static class Program
    {

        /// <summary>
        /// Builds the anchor GitHub gives a guide heading: the code in lower case with the dots removed, so
        /// <c>spf.include-missing</c> becomes <c>#spfinclude-missing</c>. A dotted anchor matches no heading.
        /// </summary>
        /// <param name="code">The finding code.</param>
        /// <returns>The anchor text without the leading <c>#</c>.</returns>
        private static string GuideAnchor(string code)
        {
            return code.ToLowerInvariant().Replace(".", string.Empty, StringComparison.Ordinal);
        }
        private static async Task<int> Main()
        {
            ExampleResolver resolver = new ExampleResolver();

            SpfResult spf = await SpfChecker.CheckAsync("example.org", resolver);
            DmarcResult dmarc = await DmarcChecker.CheckAsync("example.org", "example.org", resolver);

            DeliverabilityReport report = new DeliverabilityReport();
            foreach (DeliverabilityFinding finding in spf.Findings)
            {
                report.Add(finding);
            }

            foreach (DeliverabilityFinding finding in dmarc.Findings)
            {
                report.Add(finding);
            }

            Console.WriteLine("Domain: example.org");
            Console.WriteLine("SPF record: " + spf.Record);
            Console.WriteLine("DMARC policy: " + dmarc.EffectivePolicy);

            foreach (DeliverabilityFinding finding in report.Findings)
            {
                Console.WriteLine("[" + finding.Severity + "] " + finding.Code + ": " + finding.Message);
                Console.WriteLine("  Fix: see docs/deliverability/fix-guide.md#" + GuideAnchor(finding.Code));
            }

            Console.WriteLine("Errors: " + report.ErrorCount + ", warnings: " + report.WarningCount + ".");
            return report.Passed ? 0 : 1;
        }
    }

    /// <summary>
    /// A resolver that answers from a fixed map, which is how every test and example runs without DNS. A real caller
    /// passes <c>UdpTcpDnsResolver</c> instead.
    /// </summary>
    internal sealed class ExampleResolver : IDnsResolver
    {
        private static readonly IReadOnlyList<string> SpfRecords = new string[]
        {
            "v=spf1 include:nil1.example.org include:nil2.example.org include:nil3.example.org -all"
        };

        private static readonly IReadOnlyList<string> DmarcRecords = new string[]
        {
            "v=DMARC1; p=none; rua=mailto:dmarc@example.org"
        };

        /// <inheritdoc />
        public Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default)
        {
            if (string.Equals(name, "example.org", StringComparison.Ordinal))
            {
                return Task.FromResult(new DnsResult(DnsStatus.Ok, SpfRecords));
            }

            if (string.Equals(name, "_dmarc.example.org", StringComparison.Ordinal))
            {
                return Task.FromResult(new DnsResult(DnsStatus.Ok, DmarcRecords));
            }

            return Task.FromResult(new DnsResult(DnsStatus.NxDomain, Array.Empty<string>()));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(new DnsResult(DnsStatus.NoData, Array.Empty<string>()));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(new DnsResult(DnsStatus.NoData, Array.Empty<string>()));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(new DnsResult(DnsStatus.NoData, Array.Empty<string>()));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default)
        {
            return Task.FromResult(new DnsResult(DnsStatus.NxDomain, Array.Empty<string>()));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(new DnsResult(DnsStatus.NoData, Array.Empty<string>()));
        }
    }
}
