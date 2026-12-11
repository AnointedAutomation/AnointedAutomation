// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// Checks one domain's DMARC policy against RFC 7489: the record exists once at <c>_dmarc.&lt;domain&gt;</c>, its
    /// policy and subdomain policy are valid, its alignment and percentage tags are sane, and it names an aggregate
    /// report address.
    /// </summary>
    public static class DmarcCheck
    {
        /// <summary>Checks a domain's DMARC policy.</summary>
        /// <param name="domain">The domain to check, for example <c>example.com</c>.</param>
        /// <param name="resolver">The resolver every TXT lookup goes through.</param>
        /// <param name="ct">Cancels the checks.</param>
        /// <returns>The findings. A valid record reports <c>dmarc.valid</c> with the info severity.</returns>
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

            string name = SpfCheck.NormalizeName(domain);
            string queryName = "_dmarc." + name;
            DeliverabilityReport report = new DeliverabilityReport();

            DnsResult answer = await resolver.QueryTxtAsync(queryName, ct);
            List<string> records = new List<string>();
            for (int i = 0; i < answer.Records.Count; i++)
            {
                records.Add(answer.Records[i].Trim());
            }

            if (records.Count == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.record.missing",
                    DeliverabilitySeverity.Error,
                    "The domain has no DMARC record.",
                    queryName,
                    Docs.Dmarc));
                return report;
            }

            List<string> policies = new List<string>();
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].StartsWith("v=DMARC1", StringComparison.OrdinalIgnoreCase)
                    && (records[i].Length == 8 || records[i][8] == ';' || records[i][8] == ' '))
                {
                    policies.Add(records[i]);
                }
            }

            if (policies.Count == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.version.invalid",
                    DeliverabilitySeverity.Error,
                    "The DMARC record does not start with v=DMARC1.",
                    records[0],
                    Docs.Dmarc));
                return report;
            }
            if (policies.Count > 1)
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.record.multiple",
                    DeliverabilitySeverity.Error,
                    "The domain has more than one DMARC record.",
                    policies.Count.ToString(CultureInfo.InvariantCulture) + " records",
                    Docs.Dmarc));
                return report;
            }

            string record = policies[0];
            Dictionary<string, string> tags = ParseTags(record);

            string? policy;
            if (!tags.TryGetValue("p", out policy) || policy == null)
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.policy.missing",
                    DeliverabilitySeverity.Error,
                    "The DMARC record has no p tag.",
                    record,
                    Docs.Dmarc));
            }
            else if (!IsPolicy(policy))
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.policy.invalid",
                    DeliverabilitySeverity.Error,
                    "The DMARC policy is not none, quarantine or reject.",
                    "p=" + policy,
                    Docs.Dmarc));
            }
            else if (string.Equals(policy, "none", StringComparison.OrdinalIgnoreCase))
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.policy.none",
                    DeliverabilitySeverity.Warning,
                    "The DMARC policy is none, so failing mail is only reported.",
                    "p=none",
                    Docs.Google));
            }

            string? subdomainPolicy;
            if (tags.TryGetValue("sp", out subdomainPolicy) && subdomainPolicy != null && !IsPolicy(subdomainPolicy))
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.subdomain.policy.invalid",
                    DeliverabilitySeverity.Error,
                    "The DMARC sp policy is not none, quarantine or reject.",
                    "sp=" + subdomainPolicy,
                    Docs.Dmarc));
            }

            string? pct;
            if (tags.TryGetValue("pct", out pct) && pct != null)
            {
                int percent;
                if (!int.TryParse(pct, NumberStyles.None, CultureInfo.InvariantCulture, out percent) || percent < 0 || percent > 100)
                {
                    report.Add(new DeliverabilityFinding(
                        "dmarc.pct.invalid",
                        DeliverabilitySeverity.Error,
                        "The DMARC pct tag is not a number from 0 to 100.",
                        "pct=" + pct,
                        Docs.Dmarc));
                }
                else if (percent < 100)
                {
                    report.Add(new DeliverabilityFinding(
                        "dmarc.pct.partial",
                        DeliverabilitySeverity.Warning,
                        "The DMARC record applies its policy to less than 100 percent of mail.",
                        "pct=" + pct,
                        Docs.Dmarc));
                }
            }

            string? rua;
            if (!tags.TryGetValue("rua", out rua) || rua == null)
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.rua.missing",
                    DeliverabilitySeverity.Warning,
                    "The DMARC record has no rua address, so no aggregate reports arrive.",
                    record,
                    Docs.Dmarc));
            }
            else
            {
                string[] addresses = rua.Split(',');
                for (int i = 0; i < addresses.Length; i++)
                {
                    string address = addresses[i].Trim();
                    if (!address.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    {
                        report.Add(new DeliverabilityFinding(
                            "dmarc.rua.invalid",
                            DeliverabilitySeverity.Error,
                            "A DMARC rua address is not a mailto URI.",
                            address,
                            Docs.Dmarc));
                    }
                }
            }

            ReportAlignment(report, tags, "adkim");
            ReportAlignment(report, tags, "aspf");

            if (report.ErrorCount == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "dmarc.valid",
                    DeliverabilitySeverity.Info,
                    "The DMARC record is valid.",
                    record,
                    Docs.Dmarc));
            }

            return report;
        }

        /// <summary>Parses the semicolon-separated tag list of a DMARC record into a case-insensitive map.</summary>
        /// <param name="record">The record text.</param>
        /// <returns>Every tag with its trimmed value; a tag with no equals sign is skipped.</returns>
        internal static Dictionary<string, string> ParseTags(string record)
        {
            Dictionary<string, string> tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] parts = record.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                int equals = part.IndexOf('=');
                if (equals <= 0)
                {
                    continue;
                }
                tags[part.Substring(0, equals).Trim()] = part.Substring(equals + 1).Trim();
            }
            return tags;
        }

        /// <summary>True for the three policy values RFC 7489 section 6.3 allows.</summary>
        /// <param name="value">The policy text.</param>
        /// <returns>True for none, quarantine or reject.</returns>
        private static bool IsPolicy(string value)
        {
            return string.Equals(value, "none", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "quarantine", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "reject", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Reports an adkim or aspf tag that is not r or s (RFC 7489 section 6.3).</summary>
        /// <param name="report">The report to add to.</param>
        /// <param name="tags">The parsed tags.</param>
        /// <param name="name">The tag name.</param>
        private static void ReportAlignment(DeliverabilityReport report, Dictionary<string, string> tags, string name)
        {
            string? value;
            if (!tags.TryGetValue(name, out value) || value == null)
            {
                return;
            }
            if (string.Equals(value, "r", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "s", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            report.Add(new DeliverabilityFinding(
                "dmarc.alignment.invalid",
                DeliverabilitySeverity.Error,
                "adkim and aspf must be r or s.",
                name + "=" + value,
                Docs.Dmarc));
        }
    }
}
