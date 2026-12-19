// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Ptr
{
    /// <summary>
    /// Checks the reverse DNS of the sending addresses: every address needs a PTR name, and each PTR name needs an A
    /// or AAAA record that is the address again (forward-confirmed reverse DNS). Gmail and Yahoo ask for both. A normal
    /// outcome is a typed finding, never an exception; only a null list, no addresses or a missing resolver throws.
    /// </summary>
    public static class PtrChecker
    {
        private static readonly string DocUrl = new UriBuilder(
            Uri.UriSchemeHttps,
            "support.google.com") { Path = "/a/answer/81126" }.Uri.AbsoluteUri;

        /// <summary>Checks the reverse DNS of every sending address.</summary>
        /// <param name="sendingIps">The addresses the caller sends from. At least one is required.</param>
        /// <param name="resolver">The resolver every DNS read goes through.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>One result per address and the findings.</returns>
        /// <exception cref="ArgumentException">The list is empty or carries a null address.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="sendingIps"/> or <paramref name="resolver"/> is null.</exception>
        public static async Task<PtrResult> CheckAsync(
            IReadOnlyList<IPAddress> sendingIps,
            IDnsResolver resolver,
            CancellationToken ct = default)
        {
            if (sendingIps == null)
            {
                throw new ArgumentNullException(nameof(sendingIps));
            }
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }
            if (sendingIps.Count == 0)
            {
                throw new ArgumentException("Pass at least one sending IP address.", nameof(sendingIps));
            }

            DeliverabilityReport report = new DeliverabilityReport();
            List<PtrIpResult> results = new List<PtrIpResult>(sendingIps.Count);

            for (int i = 0; i < sendingIps.Count; i++)
            {
                IPAddress address = sendingIps[i];
                if (address == null)
                {
                    throw new ArgumentException("A sending IP address must not be null.", nameof(sendingIps));
                }
                results.Add(await CheckAddressAsync(address, resolver, report, ct));
            }

            return new PtrResult(results, report.Findings);
        }

        /// <summary>Checks one address: its PTR names, then the forward lookup of each name.</summary>
        /// <param name="address">The sending address.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The address result.</returns>
        private static async Task<PtrIpResult> CheckAddressAsync(
            IPAddress address,
            IDnsResolver resolver,
            DeliverabilityReport report,
            CancellationToken ct)
        {
            string ipText = address.ToString();
            DnsResult reverse = await resolver.QueryPtrAsync(ipText, ct);
            List<string> names = new List<string>(reverse.Records.Count);
            if (reverse.Status == DnsStatus.Ok)
            {
                for (int i = 0; i < reverse.Records.Count; i++)
                {
                    names.Add(NormalizeName(reverse.Records[i]));
                }
            }
            if (names.Count == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "ptr.missing",
                    DeliverabilitySeverity.Error,
                    "The sending address " + ipText + " has no PTR record, and Gmail and Yahoo need a reverse DNS name that the forward lookup confirms.",
                    "PTR " + ipText + " returned " + reverse.Status.ToString(),
                    DocUrl));
                return new PtrIpResult(ipText, null, false);
            }

            bool confirmed = false;
            for (int i = 0; i < names.Count && !confirmed; i++)
            {
                confirmed = await ConfirmsAsync(names[i], address, resolver, ct);
            }
            if (!confirmed)
            {
                string nameList = string.Join(", ", names);
                report.Add(new DeliverabilityFinding(
                    "ptr.not-forward-confirmed",
                    DeliverabilitySeverity.Error,
                    "No PTR name of " + ipText + " (" + nameList + ") has an A or AAAA record that is the address again, so the reverse lookup is not forward-confirmed.",
                    "PTR " + ipText + " -> " + nameList,
                    DocUrl));
            }

            return new PtrIpResult(ipText, names[0], confirmed);
        }

        /// <summary>Checks one PTR name: its A records, then its AAAA records, for the address itself.</summary>
        /// <param name="name">The PTR name.</param>
        /// <param name="address">The sending address.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>True when one A or AAAA record of the name is the address.</returns>
        private static async Task<bool> ConfirmsAsync(
            string name,
            IPAddress address,
            IDnsResolver resolver,
            CancellationToken ct)
        {
            if (ContainsAddress(await resolver.QueryAAsync(name, ct), address))
            {
                return true;
            }
            return ContainsAddress(await resolver.QueryAaaaAsync(name, ct), address);
        }

        /// <summary>Checks whether one answer carries the address itself.</summary>
        /// <param name="answer">The forward lookup answer.</param>
        /// <param name="address">The address to look for.</param>
        /// <returns>True when one record parses to the same address.</returns>
        private static bool ContainsAddress(DnsResult answer, IPAddress address)
        {
            if (answer.Status != DnsStatus.Ok)
            {
                return false;
            }

            for (int i = 0; i < answer.Records.Count; i++)
            {
                IPAddress? parsed;
                if (IPAddress.TryParse(answer.Records[i], out parsed) && parsed != null && parsed.Equals(address))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Trims and removes one trailing dot from a DNS name, which is what a PTR answer carries.</summary>
        /// <param name="name">The name.</param>
        /// <returns>The name without one trailing dot.</returns>
        private static string NormalizeName(string name)
        {
            string trimmed = name.Trim();
            if (trimmed.EndsWith(".", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return trimmed.ToLowerInvariant();
        }
    }
}
