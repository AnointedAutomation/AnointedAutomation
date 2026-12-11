// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// Everything one audit needs: the DKIM selectors, the message headers to read, and the measured sending and
    /// campaign profiles. Every value is a required constructor argument, so an audit never guesses a selector or a
    /// measurement.
    /// </summary>
    public sealed class DeliverabilityAuditOptions
    {
        private readonly IReadOnlyList<string> _selectors;

        /// <summary>Creates the options.</summary>
        /// <param name="selectors">The DKIM selectors to read. At least one is required.</param>
        /// <param name="headers">The message headers, or null when there is no message to read.</param>
        /// <param name="profile">The measured sending profile, or null when nothing was measured.</param>
        /// <param name="campaign">The 10DLC campaign, or null when there is no campaign to check.</param>
        /// <exception cref="ArgumentNullException"><paramref name="selectors"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="selectors"/> is empty.</exception>
        public DeliverabilityAuditOptions(
            IReadOnlyList<string> selectors,
            IReadOnlyDictionary<string, string>? headers,
            BulkSenderProfile? profile,
            CampaignRegistration? campaign)
        {
            if (selectors == null)
            {
                throw new ArgumentNullException(nameof(selectors));
            }
            if (selectors.Count == 0)
            {
                throw new ArgumentException("At least one selector is required.", nameof(selectors));
            }

            _selectors = new List<string>(selectors).AsReadOnly();
            Headers = headers;
            Profile = profile;
            Campaign = campaign;
        }

        /// <summary>The DKIM selectors to read.</summary>
        public IReadOnlyList<string> Selectors { get { return _selectors; } }

        /// <summary>The message headers, or null when there is no message to read.</summary>
        public IReadOnlyDictionary<string, string>? Headers { get; }

        /// <summary>The measured sending profile, or null when nothing was measured.</summary>
        public BulkSenderProfile? Profile { get; }

        /// <summary>The 10DLC campaign, or null when there is no campaign to check.</summary>
        public CampaignRegistration? Campaign { get; }
    }

    /// <summary>
    /// The result of one audit: the report for each area, the readiness score and every finding in one report.
    /// <see cref="ToJson"/> writes the combined report in the shape the npm package writes.
    /// </summary>
    public sealed class DeliverabilityAuditResult
    {
        internal DeliverabilityAuditResult(
            string domain,
            DeliverabilityReport spf,
            DeliverabilityReport dkim,
            DeliverabilityReport dmarc,
            DeliverabilityReport unsubscribe,
            BulkSenderResult bulk,
            DeliverabilityReport? campaign,
            DeliverabilityReport report)
        {
            Domain = domain;
            Spf = spf;
            Dkim = dkim;
            Dmarc = dmarc;
            Unsubscribe = unsubscribe;
            Bulk = bulk;
            Campaign = campaign;
            Report = report;
        }

        /// <summary>The domain that was checked.</summary>
        public string Domain { get; }

        /// <summary>The SPF findings.</summary>
        public DeliverabilityReport Spf { get; }

        /// <summary>The DKIM findings.</summary>
        public DeliverabilityReport Dkim { get; }

        /// <summary>The DMARC findings.</summary>
        public DeliverabilityReport Dmarc { get; }

        /// <summary>The unsubscribe header findings.</summary>
        public DeliverabilityReport Unsubscribe { get; }

        /// <summary>The bulk-sender score and the findings it adds.</summary>
        public BulkSenderResult Bulk { get; }

        /// <summary>The 10DLC findings, or null when no campaign was checked.</summary>
        public DeliverabilityReport? Campaign { get; }

        /// <summary>Every finding of every area in one report.</summary>
        public DeliverabilityReport Report { get; }

        /// <summary>The bulk-sender readiness score, 0-100.</summary>
        public int Score { get { return Bulk.Score; } }

        /// <summary>True when no area reports an error.</summary>
        public bool Passed { get { return Report.Passed; } }

        /// <summary>Writes the combined report as JSON, the same text the npm package writes.</summary>
        /// <returns>The JSON report.</returns>
        public string ToJson()
        {
            return Report.ToJson();
        }

        /// <summary>Renders the audit as a readable multi-line report.</summary>
        /// <returns>The readable text.</returns>
        public string ToText()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("Deliverability audit for ").Append(Domain).Append('\n');
            builder.Append("Score: ").Append(Score.ToString(CultureInfo.InvariantCulture)).Append(" of 100").Append('\n');
            builder.Append("Passed: ").Append(Passed ? "yes" : "no").Append('\n');
            builder.Append("Errors: ").Append(Report.ErrorCount.ToString(CultureInfo.InvariantCulture))
                .Append(", warnings: ").Append(Report.WarningCount.ToString(CultureInfo.InvariantCulture))
                .Append(", info: ").Append(Report.InfoCount.ToString(CultureInfo.InvariantCulture)).Append('\n');

            IReadOnlyList<DeliverabilityFinding> findings = Report.Findings;
            for (int i = 0; i < findings.Count; i++)
            {
                builder.Append("  ").Append(findings[i]).Append('\n');
            }

            return builder.ToString();
        }
    }

    /// <summary>
    /// Runs every check for one domain: SPF, DKIM and DMARC through the resolver, the unsubscribe headers when the
    /// caller supplies them, the bulk-sender score, and the 10DLC campaign when the caller supplies one.
    /// </summary>
    public static class DeliverabilityAudit
    {
        /// <summary>Audits one domain.</summary>
        /// <param name="domain">The sending domain, for example <c>example.com</c>.</param>
        /// <param name="options">The selectors, headers, profile and campaign.</param>
        /// <param name="resolver">The resolver every DNS lookup goes through.</param>
        /// <param name="ct">Cancels the audit.</param>
        /// <returns>The per-area reports, the score and the combined report.</returns>
        /// <exception cref="ArgumentException"><paramref name="domain"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> or <paramref name="resolver"/> is null.</exception>
        public static async Task<DeliverabilityAuditResult> AuditAsync(
            string domain,
            DeliverabilityAuditOptions options,
            IDnsResolver resolver,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A domain is required.", nameof(domain));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }

            string name = SpfCheck.NormalizeName(domain);

            // One query per name and type for the whole audit: a repeated include or alias costs one lookup.
            IDnsResolver cached = new CachingDnsResolver(resolver);
            DeliverabilityReport spf = await SpfCheck.CheckAsync(name, cached, ct);
            DeliverabilityReport dkim = await DkimCheck.CheckAsync(name, options.Selectors, cached, ct);
            DeliverabilityReport dmarc = await DmarcCheck.CheckAsync(name, cached, ct);

            DeliverabilityReport unsubscribe;
            IReadOnlyDictionary<string, string>? headers = options.Headers;
            if (headers == null)
            {
                unsubscribe = new DeliverabilityReport();
            }
            else
            {
                unsubscribe = ListUnsubscribeCheck.Check(headers);
            }

            BulkSenderResult bulk = BulkSenderCheck.Check(spf, dkim, dmarc, unsubscribe, options.Profile);

            DeliverabilityReport? campaign = null;
            CampaignRegistration? campaignProfile = options.Campaign;
            if (campaignProfile != null)
            {
                campaign = CampaignCheck.Check(campaignProfile);
            }

            DeliverabilityReport report = new DeliverabilityReport();
            report.AddRange(spf.Findings);
            report.AddRange(dkim.Findings);
            report.AddRange(dmarc.Findings);
            if (headers != null)
            {
                report.AddRange(unsubscribe.Findings);
            }
            report.AddRange(bulk.Report.Findings);
            if (campaign != null)
            {
                report.AddRange(campaign.Findings);
            }

            return new DeliverabilityAuditResult(name, spf, dkim, dmarc, unsubscribe, bulk, campaign, report);
        }
    }
}
