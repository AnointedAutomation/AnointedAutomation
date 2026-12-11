// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// What the caller measured about its sending, for the bulk-sender readiness score. A null profile means "not
    /// measured", so the score never assumes a good or a bad value.
    /// </summary>
    public sealed class BulkSenderProfile
    {
        /// <summary>Creates a profile.</summary>
        /// <param name="spamRatePercent">
        /// The spam rate from Google Postmaster Tools or the provider's own complaint rate, as a percentage, for
        /// example <c>0.05</c> for 0.05 percent.
        /// </param>
        /// <param name="tlsEnabled">True when the sending host offers SMTP TLS.</param>
        /// <param name="reverseDnsValid">True when forward and reverse DNS agree for the sending address.</param>
        /// <exception cref="ArgumentException">The spam rate is negative or above 100.</exception>
        public BulkSenderProfile(double spamRatePercent, bool tlsEnabled, bool reverseDnsValid)
        {
            if (double.IsNaN(spamRatePercent) || spamRatePercent < 0 || spamRatePercent > 100)
            {
                throw new ArgumentException("spamRatePercent must be from 0 to 100.", nameof(spamRatePercent));
            }

            SpamRatePercent = spamRatePercent;
            TlsEnabled = tlsEnabled;
            ReverseDnsValid = reverseDnsValid;
        }

        /// <summary>The spam rate as a percentage, for example <c>0.05</c> for 0.05 percent.</summary>
        public double SpamRatePercent { get; }

        /// <summary>True when the sending host offers SMTP TLS.</summary>
        public bool TlsEnabled { get; }

        /// <summary>True when forward and reverse DNS agree for the sending address.</summary>
        public bool ReverseDnsValid { get; }
    }

    /// <summary>
    /// The bulk-sender readiness score and its findings, over the authentication checks and an optional measurement
    /// profile.
    /// </summary>
    public sealed class BulkSenderResult
    {
        /// <summary>Creates the result.</summary>
        /// <param name="score">The 0-100 readiness score.</param>
        /// <param name="report">The findings.</param>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The score is outside 0-100.</exception>
        internal BulkSenderResult(int score, DeliverabilityReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }
            if (score < 0 || score > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(score));
            }

            Score = score;
            Report = report;
        }

        /// <summary>The 0-100 readiness score.</summary>
        public int Score { get; }

        /// <summary>The findings.</summary>
        public DeliverabilityReport Report { get; }
    }

    /// <summary>
    /// Scores Gmail and Yahoo bulk-sender readiness. The authentication checks each cost 20 points when they report an
    /// error, a high spam rate costs 20, and every warning costs 5, so the score reaches 0 only through real problems.
    /// </summary>
    public static class BulkSenderCheck
    {
        /// <summary>Scores the four checks and the optional profile.</summary>
        /// <param name="spf">The SPF report.</param>
        /// <param name="dkim">The DKIM report.</param>
        /// <param name="dmarc">The DMARC report.</param>
        /// <param name="unsubscribe">The unsubscribe header report.</param>
        /// <param name="profile">The measured sending profile, or null when nothing was measured.</param>
        /// <returns>The findings and the score.</returns>
        /// <exception cref="ArgumentNullException">A report is null.</exception>
        public static BulkSenderResult Check(
            DeliverabilityReport spf,
            DeliverabilityReport dkim,
            DeliverabilityReport dmarc,
            DeliverabilityReport unsubscribe,
            BulkSenderProfile? profile)
        {
            if (spf == null)
            {
                throw new ArgumentNullException(nameof(spf));
            }
            if (dkim == null)
            {
                throw new ArgumentNullException(nameof(dkim));
            }
            if (dmarc == null)
            {
                throw new ArgumentNullException(nameof(dmarc));
            }
            if (unsubscribe == null)
            {
                throw new ArgumentNullException(nameof(unsubscribe));
            }

            DeliverabilityReport report = new DeliverabilityReport();
            int score = 100;

            score -= ReportArea(report, spf, "SPF", "readiness.spf.failed", Docs.Spf);
            score -= ReportArea(report, dkim, "DKIM", "readiness.dkim.failed", Docs.Dkim);
            score -= ReportArea(report, dmarc, "DMARC", "readiness.dmarc.failed", Docs.Dmarc);
            score -= ReportArea(report, unsubscribe, "unsubscribe headers", "readiness.unsubscribe.failed", Docs.OneClick);

            if (profile != null)
            {
                if (profile.SpamRatePercent >= 0.3)
                {
                    score -= 20;
                    report.Add(new DeliverabilityFinding(
                        "readiness.spam-rate.high",
                        DeliverabilitySeverity.Error,
                        "The spam rate is 0.30 percent or more, so bulk mail is filtered.",
                        PercentText(profile.SpamRatePercent) + " percent",
                        Docs.Google));
                }
                else if (profile.SpamRatePercent >= 0.1)
                {
                    score -= 5;
                    report.Add(new DeliverabilityFinding(
                        "readiness.spam-rate.elevated",
                        DeliverabilitySeverity.Warning,
                        "The spam rate is 0.10 percent or more; aim below 0.10 percent.",
                        PercentText(profile.SpamRatePercent) + " percent",
                        Docs.Google));
                }

                if (!profile.ReverseDnsValid)
                {
                    score -= 5;
                    report.Add(new DeliverabilityFinding(
                        "readiness.reverse-dns.missing",
                        DeliverabilitySeverity.Warning,
                        "Forward and reverse DNS do not agree for the sending address.",
                        "reverse DNS",
                        Docs.Google));
                }
                if (!profile.TlsEnabled)
                {
                    score -= 5;
                    report.Add(new DeliverabilityFinding(
                        "readiness.tls.missing",
                        DeliverabilitySeverity.Warning,
                        "The sending host does not offer TLS.",
                        "TLS",
                        Docs.Google));
                }
            }
            else
            {
                report.Add(new DeliverabilityFinding(
                    "readiness.profile.skipped",
                    DeliverabilitySeverity.Info,
                    "No spam rate, TLS or reverse DNS was provided, so those checks were skipped.",
                    "profile",
                    Docs.Google));
            }

            if (score < 0)
            {
                score = 0;
            }

            report.Add(new DeliverabilityFinding(
                "readiness.score",
                DeliverabilitySeverity.Info,
                "Bulk-sender readiness score is " + score + " of 100.",
                score.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Docs.Google));

            return new BulkSenderResult(score, report);
        }

        /// <summary>Adds one error finding for an area that failed and returns its cost.</summary>
        /// <param name="report">The report to add to.</param>
        /// <param name="area">The report being judged.</param>
        /// <param name="label">The area name for the message.</param>
        /// <param name="code">The finding code.</param>
        /// <param name="docUrl">The documentation URL.</param>
        /// <returns>20 when the area has an error, otherwise 0.</returns>
        private static int ReportArea(DeliverabilityReport report, DeliverabilityReport area, string label, string code, string docUrl)
        {
            if (area.ErrorCount == 0)
            {
                return 0;
            }

            report.Add(new DeliverabilityFinding(
                code,
                DeliverabilitySeverity.Error,
                label + " has an error, so bulk mail from this domain is rejected or spam-foldered.",
                area.ErrorCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + " errors",
                docUrl));
            return 20;
        }

        /// <summary>Formats a percentage with two decimals, independent of the caller's culture.</summary>
        /// <param name="value">The percentage.</param>
        /// <returns>The text, for example <c>0.30</c>.</returns>
        private static string PercentText(double value)
        {
            return value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
