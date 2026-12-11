// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// Checks one domain's SPF policy against RFC 7208: the record exists once, its mechanisms are valid, its DNS
    /// lookups stay within the limit of 10 and its void lookups within 2, and it states an <c>all</c> mechanism.
    /// Includes and redirects are followed, so a broken include is reported where it is named.
    /// </summary>
    public static class SpfCheck
    {
        /// <summary>Checks a domain's SPF policy.</summary>
        /// <param name="domain">The domain to check, for example <c>example.com</c>.</param>
        /// <param name="resolver">The resolver every TXT lookup goes through.</param>
        /// <param name="ct">Cancels the checks.</param>
        /// <returns>The findings. A valid record reports <c>spf.valid</c> with the info severity.</returns>
        /// <exception cref="ArgumentException"><paramref name="domain"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="resolver"/> is null.</exception>
        public static async Task<DeliverabilityReport> CheckAsync(string domain, IDnsResolver resolver, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A domain is required.", nameof(domain));
            }
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }

            string name = NormalizeName(domain);
            DeliverabilityReport report = new DeliverabilityReport();

            // RFC 7208 section 4.5: the policy is the set of TXT records that begin with v=spf1.
            DnsResult answer = await resolver.QueryTxtAsync(name, ct);
            List<string> records = SpfRecords(answer);
            if (records.Count == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "spf.record.missing",
                    DeliverabilitySeverity.Error,
                    "The domain has no SPF record.",
                    name,
                    Docs.Spf));
                return report;
            }
            if (records.Count > 1)
            {
                report.Add(new DeliverabilityFinding(
                    "spf.record.multiple",
                    DeliverabilitySeverity.Error,
                    "The domain has more than one SPF record.",
                    records.Count.ToString(CultureInfo.InvariantCulture) + " records",
                    Docs.Spf));
                return report;
            }

            Evaluation evaluation = new Evaluation(resolver, ct);
            bool valid = await evaluation.EvaluateAsync(name, records[0], 0, report);

            if (evaluation.Lookups > 10)
            {
                report.Add(new DeliverabilityFinding(
                    "spf.lookup.limit",
                    DeliverabilitySeverity.Error,
                    "The SPF record needs more than 10 DNS lookups.",
                    evaluation.Lookups.ToString(CultureInfo.InvariantCulture) + " lookups",
                    Docs.Spf));
            }
            if (evaluation.Voids > 2)
            {
                report.Add(new DeliverabilityFinding(
                    "spf.void.lookup.limit",
                    DeliverabilitySeverity.Warning,
                    "The SPF record has more than 2 void lookups.",
                    evaluation.Voids.ToString(CultureInfo.InvariantCulture) + " void lookups",
                    Docs.Spf));
            }

            if (report.ErrorCount == 0 && valid)
            {
                report.Add(new DeliverabilityFinding(
                    "spf.valid",
                    DeliverabilitySeverity.Info,
                    "The SPF record is valid.",
                    records[0],
                    Docs.Spf));
            }

            return report;
        }

        /// <summary>The TXT records that begin with <c>v=spf1</c>, which RFC 7208 treats as SPF policies.</summary>
        /// <param name="answer">The TXT answer to filter.</param>
        /// <returns>Every SPF record in the answer, in the order DNS returned them.</returns>
        internal static List<string> SpfRecords(DnsResult answer)
        {
            List<string> records = new List<string>();
            for (int i = 0; i < answer.Records.Count; i++)
            {
                string record = answer.Records[i].Trim();
                if (record.StartsWith("v=spf1", StringComparison.OrdinalIgnoreCase)
                    && (record.Length == 6 || record[6] == ' ' || record[6] == '\t'))
                {
                    records.Add(record);
                }
            }
            return records;
        }

        /// <summary>Strips a trailing dot and lower-cases a DNS name, so one domain has one form.</summary>
        /// <param name="name">The name to normalize.</param>
        /// <returns>The normalized name.</returns>
        internal static string NormalizeName(string name)
        {
            string trimmed = name.Trim();
            if (trimmed.EndsWith(".", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return trimmed.ToLowerInvariant();
        }

        /// <summary>Walks one SPF record, counting lookups and voids and following includes and redirects once each.</summary>
        private sealed class Evaluation
        {
            private readonly IDnsResolver _resolver;
            private readonly CancellationToken _ct;
            private readonly HashSet<string> _visited;

            internal Evaluation(IDnsResolver resolver, CancellationToken ct)
            {
                _resolver = resolver;
                _ct = ct;
                _visited = new HashSet<string>(StringComparer.Ordinal);
            }

            /// <summary>DNS lookups the record needs, the number RFC 7208 section 4.6.4 limits to 10.</summary>
            internal int Lookups { get; private set; }

            /// <summary>Lookups that returned no answer, which RFC 7208 section 4.6.4 limits to 2.</summary>
            internal int Voids { get; private set; }

            /// <summary>Evaluates one record and adds its findings to the report.</summary>
            /// <param name="domain">The domain the record belongs to.</param>
            /// <param name="record">The SPF record text.</param>
            /// <param name="depth">How many includes deep the record is; 10 stops a loop of aliases.</param>
            /// <param name="report">The report to add findings to.</param>
            /// <returns>True when the record is well formed.</returns>
            internal async Task<bool> EvaluateAsync(string domain, string record, int depth, DeliverabilityReport report)
            {
                string[] terms = record.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (!string.Equals(terms[0], "v=spf1", StringComparison.OrdinalIgnoreCase))
                {
                    report.Add(new DeliverabilityFinding(
                        "spf.version.invalid",
                        DeliverabilitySeverity.Error,
                        "The SPF record does not start with v=spf1.",
                        record,
                        Docs.Spf));
                    return false;
                }

                bool valid = true;
                bool hasAll = false;
                bool hasRedirect = false;

                for (int i = 1; i < terms.Length; i++)
                {
                    string term = terms[i];
                    if (term.Length > 1 && (term[0] == '+' || term[0] == '-' || term[0] == '~' || term[0] == '?'))
                    {
                        term = term.Substring(1);
                    }

                    if (string.Equals(term, "all", StringComparison.OrdinalIgnoreCase))
                    {
                        hasAll = true;
                        continue;
                    }
                    if (term.StartsWith("include:", StringComparison.OrdinalIgnoreCase))
                    {
                        Lookups++;
                        await FollowAsync(term.Substring(8), "include", depth, report);
                        continue;
                    }
                    if (term.StartsWith("redirect=", StringComparison.OrdinalIgnoreCase))
                    {
                        Lookups++;
                        hasRedirect = true;
                        await FollowAsync(term.Substring(9), "redirect", depth, report);
                        continue;
                    }
                    if (IsMechanism(term, "a") || IsMechanism(term, "mx") || IsMechanism(term, "ptr"))
                    {
                        Lookups++;
                        continue;
                    }
                    if (term.StartsWith("exists:", StringComparison.OrdinalIgnoreCase))
                    {
                        Lookups++;
                        continue;
                    }
                    if (term.StartsWith("ip4:", StringComparison.OrdinalIgnoreCase))
                    {
                        valid = ValidAddress(term.Substring(4), AddressFamilyHint.Ipv4, term, report) && valid;
                        continue;
                    }
                    if (term.StartsWith("ip6:", StringComparison.OrdinalIgnoreCase))
                    {
                        valid = ValidAddress(term.Substring(4), AddressFamilyHint.Ipv6, term, report) && valid;
                        continue;
                    }
                    if (term.StartsWith("exp=", StringComparison.OrdinalIgnoreCase))
                    {
                        // RFC 7208 section 6.2: exp names an explanation, not a DNS mechanism, so it is not counted.
                        continue;
                    }
                    if (term.IndexOf('=') > 0)
                    {
                        // RFC 7208 section 6: an unknown modifier must be ignored.
                        continue;
                    }

                    report.Add(new DeliverabilityFinding(
                        "spf.mechanism.invalid",
                        DeliverabilitySeverity.Error,
                        "The SPF record has an unknown mechanism.",
                        terms[i],
                        Docs.Spf));
                    valid = false;
                }

                if (!hasAll && !hasRedirect)
                {
                    // RFC 7208 section 6.1: without all or redirect the record permits every sender as neutral.
                    report.Add(new DeliverabilityFinding(
                        "spf.all.missing",
                        DeliverabilitySeverity.Warning,
                        "The SPF record has no all mechanism.",
                        record,
                        Docs.Spf));
                }

                return valid;
            }

            /// <summary>Reads the TXT records of an include or redirect target and evaluates its policy.</summary>
            /// <param name="target">The target domain.</param>
            /// <param name="kind">Either <c>include</c> or <c>redirect</c>.</param>
            /// <param name="depth">The current include depth.</param>
            /// <param name="report">The report to add findings to.</param>
            private async Task FollowAsync(string target, string kind, int depth, DeliverabilityReport report)
            {
                string name = NormalizeName(target);
                DnsResult answer = await _resolver.QueryTxtAsync(name, _ct);
                List<string> records = SpfRecords(answer);
                if (records.Count == 0)
                {
                    // RFC 7208 section 5.2: an include or redirect with no SPF record is a permerror, and the
                    // empty answer is also a void lookup under section 4.6.4.
                    Voids++;
                    report.Add(new DeliverabilityFinding(
                        string.Equals(kind, "include", StringComparison.Ordinal) ? "spf.include.missing" : "spf.redirect.missing",
                        DeliverabilitySeverity.Error,
                        string.Equals(kind, "include", StringComparison.Ordinal)
                            ? "An include names a domain with no SPF record."
                            : "The redirect names a domain with no SPF record.",
                        name,
                        Docs.Spf));
                    return;
                }
                if (records.Count > 1)
                {
                    report.Add(new DeliverabilityFinding(
                        "spf.include.multiple",
                        DeliverabilitySeverity.Error,
                        "The target domain has more than one SPF record.",
                        name,
                        Docs.Spf));
                    return;
                }

                if (depth >= 10 || !_visited.Add(name))
                {
                    return;
                }

                await EvaluateAsync(name, records[0], depth + 1, report);
            }

            private static bool IsMechanism(string term, string mechanism)
            {
                if (string.Equals(term, mechanism, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (term.StartsWith(mechanism + ":", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                return term.StartsWith(mechanism + "/", StringComparison.OrdinalIgnoreCase);
            }

            private static bool ValidAddress(string value, AddressFamilyHint hint, string term, DeliverabilityReport report)
            {
                string candidate = value;
                IPAddress? address;
                if (!IPAddress.TryParse(candidate, out address) || address == null)
                {
                    report.Add(new DeliverabilityFinding(
                        "spf.mechanism.invalid",
                        DeliverabilitySeverity.Error,
                        "The SPF record has an unknown mechanism.",
                        term,
                        Docs.Spf));
                    return false;
                }

                bool isV4 = address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork;
                if ((hint == AddressFamilyHint.Ipv4 && !isV4) || (hint == AddressFamilyHint.Ipv6 && isV4))
                {
                    report.Add(new DeliverabilityFinding(
                        "spf.mechanism.invalid",
                        DeliverabilitySeverity.Error,
                        "The SPF record has an unknown mechanism.",
                        term,
                        Docs.Spf));
                    return false;
                }
                return true;
            }

            private enum AddressFamilyHint
            {
                Ipv4,
                Ipv6
            }
        }
    }
}
