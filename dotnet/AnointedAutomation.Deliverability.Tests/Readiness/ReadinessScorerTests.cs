// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AnointedAutomation.Deliverability.Dkim;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Ptr;
using AnointedAutomation.Deliverability.Readiness;
using AnointedAutomation.Deliverability.Spf;
using AnointedAutomation.Deliverability.Unsubscribe;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #842: the Gmail and Yahoo bulk-sender readiness score, built from typed results and the embedded
    /// requirements table, with no network read.
    /// </summary>
    public class ReadinessScorerTests
    {
        private const string GoogleSource = "https://support.google.com/a/answer/81126";
        private const string YahooSource = "https://senders.yahooinc.com/best-practices";

        /// <summary>Proves a fully compliant bulk marketing sender scores 100 and is ready for both providers.</summary>
        [Fact]
        public void FullyCompliant_Score100Ready()
        {
            ReadinessReport report = ReadinessScorer.LoadDefault().Score(CompliantInput(), Profile(0.1m));

            Assert.Equal(2, report.Providers.Count);
            Assert.Equal("gmail", report.Providers[0].Provider);
            Assert.Equal("yahoo", report.Providers[1].Provider);
            Assert.Equal(100, report.Providers[0].Score);
            Assert.Equal(100, report.Providers[1].Score);
            Assert.True(report.Providers[0].Ready);
            Assert.True(report.Providers[1].Ready);
        }

        /// <summary>Proves a missing DMARC record fails a hard row, caps the score at 69 and leaves the sender not ready.</summary>
        [Fact]
        public void MissingDmarc_CappedAt69NotReady()
        {
            ReadinessInput input = new ReadinessInput(
                Spf(false),
                Dkim(2048),
                Dmarc(DmarcPolicy.Missing, false),
                Unsubscribe(true),
                Ptr(true));

            ReadinessReport report = ReadinessScorer.LoadDefault().Score(input, Profile(0.1m));

            Assert.Equal(69, report.Providers[0].Score);
            Assert.False(report.Providers[0].Ready);
            Assert.Contains("dmarc", report.Providers[0].Failed);
            Assert.Equal(RequirementStatus.Failed, StatusOf(report.Providers[0], "dmarc"));
            Assert.Contains("bulk senders", FindingOf(report, "gmail:dmarc").Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a failed hard row that is not bulk-only does not tell a non-bulk sender it is a bulk rule.</summary>
        [Fact]
        public void NonBulkSpfFailure_MessageDoesNotSayBulkSenders()
        {
            ReadinessInput input = new ReadinessInput(
                Spf(true),
                Dkim(2048),
                Dmarc(DmarcPolicy.Reject, false),
                Unsubscribe(true),
                Ptr(true));
            SenderProfile profile = new SenderProfile(SenderVolume.NonBulk, MessageKind.Marketing, 0.1m);

            ReadinessReport report = ReadinessScorer.LoadDefault().Score(input, profile);

            DeliverabilityFinding finding = FindingOf(report, "gmail:spf");
            Assert.Equal("readiness.requirement-failed", finding.Code);
            Assert.DoesNotContain("bulk senders", finding.Message, StringComparison.Ordinal);
            Assert.Contains("hard requirement", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves an SPF error fails the SPF row and the sender is not ready.</summary>
        [Fact]
        public void SpfOverLimit_FailsSpfRow()
        {
            ReadinessInput input = new ReadinessInput(
                Spf(true),
                Dkim(2048),
                Dmarc(DmarcPolicy.Reject, false),
                Unsubscribe(true),
                Ptr(true));

            ReadinessReport report = ReadinessScorer.LoadDefault().Score(input, Profile(0.1m));

            Assert.Equal(RequirementStatus.Failed, StatusOf(report.Providers[0], "spf"));
            Assert.Contains("spf", report.Providers[0].Failed);
            Assert.Equal(69, report.Providers[0].Score);
            Assert.False(report.Providers[0].Ready);
        }

        /// <summary>Proves marketing bulk mail without one-click unsubscribe fails that row for both providers.</summary>
        [Fact]
        public void NoOneClick_MarketingBulk_Fails()
        {
            ReadinessInput input = new ReadinessInput(
                Spf(false),
                Dkim(2048),
                Dmarc(DmarcPolicy.Reject, false),
                Unsubscribe(false),
                Ptr(true));

            ReadinessReport report = ReadinessScorer.LoadDefault().Score(input, Profile(0.1m));

            Assert.Equal(RequirementStatus.Failed, StatusOf(report.Providers[0], "one-click-unsubscribe"));
            Assert.Contains("one-click-unsubscribe", report.Providers[1].Failed);
            Assert.Equal(69, report.Providers[0].Score);
            Assert.False(report.Providers[1].Ready);
        }

        /// <summary>Proves transactional mail marks the one-click row not applicable instead of failing it.</summary>
        [Fact]
        public void TransactionalOnly_UnsubscribeNotApplicable()
        {
            ReadinessInput input = new ReadinessInput(
                Spf(false),
                Dkim(2048),
                Dmarc(DmarcPolicy.Reject, false),
                null,
                Ptr(true));
            SenderProfile profile = new SenderProfile(SenderVolume.Bulk, MessageKind.Transactional, 0.1m);

            ReadinessReport report = ReadinessScorer.LoadDefault().Score(input, profile);

            Assert.Equal(RequirementStatus.NotApplicable, StatusOf(report.Providers[0], "one-click-unsubscribe"));
            Assert.DoesNotContain("one-click-unsubscribe", report.Providers[0].NotAssessed);
            Assert.Equal(100, report.Providers[0].Score);
            Assert.True(report.Providers[0].Ready);
        }

        /// <summary>Proves a spam rate of 0.4 percent fails the spam-rate row and caps the score at 69.</summary>
        [Fact]
        public void SpamRate0_4_Fails()
        {
            ReadinessReport report = ReadinessScorer.LoadDefault().Score(CompliantInput(), Profile(0.4m));

            Assert.Equal(RequirementStatus.Failed, StatusOf(report.Providers[0], "spam-rate"));
            Assert.Contains("spam-rate", report.Providers[1].Failed);
            Assert.Equal(69, report.Providers[0].Score);
            Assert.False(report.Providers[0].Ready);
        }

        /// <summary>Proves a missing spam rate is not assessed, keeps the score at 100 and leaves the sender not ready.</summary>
        [Fact]
        public void NoSpamRate_NotAssessed_NotReady()
        {
            ReadinessReport report = ReadinessScorer.LoadDefault().Score(CompliantInput(), Profile(null));

            Assert.Equal(RequirementStatus.NotAssessed, StatusOf(report.Providers[0], "spam-rate"));
            Assert.Contains("spam-rate", report.Providers[0].NotAssessed);
            Assert.Equal(100, report.Providers[0].Score);
            Assert.False(report.Providers[0].Ready);
        }

        /// <summary>Proves a heavier SPF weight in a loaded table changes the score with no code change.</summary>
        [Fact]
        public void AlternativeTable_WeightChange_ChangesScore()
        {
            ReadinessInput input = new ReadinessInput(
                Spf(true),
                Dkim(2048),
                Dmarc(DmarcPolicy.Reject, false),
                Unsubscribe(true),
                Ptr(true));

            ReadinessReport standard = ReadinessScorer.LoadDefault().Score(input, Profile(0.1m));
            ReadinessReport alternative = Load(AlternativeTable).Score(input, Profile(0.1m));

            Assert.Equal(69, standard.Providers[0].Score);
            Assert.Equal(55, alternative.Providers[0].Score);
            Assert.NotEqual(standard.Providers[0].Score, alternative.Providers[0].Score);
        }

        /// <summary>Proves an unknown check name in a loaded table is rejected with InvalidDataException.</summary>
        [Fact]
        public void UnknownCheckName_Throws()
        {
            string table = "["
                + "{\"id\":\"spf\",\"provider\":\"gmail\",\"check\":\"spf-magic\",\"hard\":true,\"bulkOnly\":false,"
                + "\"marketingOnly\":false,\"weight\":20,\"source\":\"" + GoogleSource + "\"},"
                + "{\"id\":\"spf\",\"provider\":\"yahoo\",\"check\":\"spf-valid\",\"hard\":true,\"bulkOnly\":false,"
                + "\"marketingOnly\":false,\"weight\":20,\"source\":\"" + YahooSource + "\"}"
                + "]";

            Assert.Throws<InvalidDataException>(() => Load(table));
        }

        /// <summary>Proves an undetermined sender volume fails fast when the profile is built.</summary>
        [Fact]
        public void ProfileVolumeNone_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new SenderProfile(SenderVolume.None, MessageKind.Marketing, 0.1m));
        }

        /// <summary>Proves the same input twice writes the same JSON, so a run is reproducible.</summary>
        [Fact]
        public void SameInput_IdenticalJsonTwice()
        {
            ReadinessScorer scorer = ReadinessScorer.LoadDefault();
            string first = scorer.Score(CompliantInput(), Profile(0.1m)).ToJson();
            string second = scorer.Score(CompliantInput(), Profile(0.1m)).ToJson();

            Assert.Equal(first, second);
            Assert.Contains("\"providers\"", first, StringComparison.Ordinal);
            Assert.Contains("\"notAssessed\"", first, StringComparison.Ordinal);
        }

        private const string AlternativeTable = """
        [
          { "id": "spf", "provider": "gmail", "check": "spf-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 50, "source": "https://support.google.com/a/answer/81126" },
          { "id": "dkim", "provider": "gmail", "check": "dkim-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 20, "source": "https://support.google.com/a/answer/81126" },
          { "id": "dmarc", "provider": "gmail", "check": "dmarc-published", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 20, "source": "https://support.google.com/a/answer/81126" },
          { "id": "ptr", "provider": "gmail", "check": "ptr-forward-confirmed", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 10, "source": "https://support.google.com/a/answer/81126" },
          { "id": "spam-rate", "provider": "gmail", "check": "spam-rate-below-0.30", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 10, "source": "https://support.google.com/a/answer/81126" },
          { "id": "spf", "provider": "yahoo", "check": "spf-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 50, "source": "https://senders.yahooinc.com/best-practices" },
          { "id": "dkim", "provider": "yahoo", "check": "dkim-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 20, "source": "https://senders.yahooinc.com/best-practices" },
          { "id": "dmarc", "provider": "yahoo", "check": "dmarc-published", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 20, "source": "https://senders.yahooinc.com/best-practices" },
          { "id": "ptr", "provider": "yahoo", "check": "ptr-forward-confirmed", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 10, "source": "https://senders.yahooinc.com/best-practices" },
          { "id": "spam-rate", "provider": "yahoo", "check": "spam-rate-below-0.30", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 10, "source": "https://senders.yahooinc.com/best-practices" }
        ]
        """;

        private static ReadinessScorer Load(string table)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(table);
            using (MemoryStream stream = new MemoryStream(bytes))
            {
                return ReadinessScorer.Load(stream);
            }
        }

        private static SenderProfile Profile(decimal? spamRate)
        {
            return new SenderProfile(SenderVolume.Bulk, MessageKind.Marketing, spamRate);
        }

        private static ReadinessInput CompliantInput()
        {
            return new ReadinessInput(
                Spf(false),
                Dkim(2048),
                Dmarc(DmarcPolicy.Reject, false),
                Unsubscribe(true),
                Ptr(true));
        }

        private static SpfResult Spf(bool broken)
        {
            List<DeliverabilityFinding> findings = new List<DeliverabilityFinding>();
            if (broken)
            {
                findings.Add(new DeliverabilityFinding(
                    "spf.too-many-lookups",
                    DeliverabilitySeverity.Error,
                    "The tree needs more than 10 lookups.",
                    "11 lookups",
                    "https://www.rfc-editor.org/rfc/rfc7208#section-4.6.4"));
            }

            return new SpfResult(
                "example.com",
                "v=spf1 -all",
                1,
                0,
                new string[] { "include:_spf.example.net" },
                Array.Empty<string>(),
                findings);
        }

        private static DkimResult Dkim(int bits)
        {
            List<DkimSelectorResult> selectors = new List<DkimSelectorResult>();
            selectors.Add(new DkimSelectorResult("selector1", true, "rsa", bits, false, false));
            return new DkimResult("example.com", selectors, Array.Empty<DeliverabilityFinding>());
        }

        private static DmarcResult Dmarc(DmarcPolicy policy, bool error)
        {
            List<DeliverabilityFinding> findings = new List<DeliverabilityFinding>();
            if (error)
            {
                findings.Add(new DeliverabilityFinding(
                    "dmarc.syntax",
                    DeliverabilitySeverity.Error,
                    "The record is not valid.",
                    "v=DMARC1; p=",
                    "https://www.rfc-editor.org/rfc/rfc7489#section-6.3"));
            }

            return new DmarcResult(
                "example.com",
                "v=DMARC1; p=reject",
                DmarcRecordSource.Domain,
                policy,
                100,
                'r',
                'r',
                Array.Empty<string>(),
                Array.Empty<string>(),
                findings);
        }

        private static UnsubscribeResult Unsubscribe(bool oneClick)
        {
            List<DeliverabilityFinding> findings = new List<DeliverabilityFinding>();
            if (!oneClick)
            {
                findings.Add(new DeliverabilityFinding(
                    "unsub.no-post-header",
                    DeliverabilitySeverity.Error,
                    "Marketing mail has no List-Unsubscribe-Post header.",
                    "no List-Unsubscribe-Post header",
                    "https://www.rfc-editor.org/rfc/rfc8058#section-3.1"));
            }

            return new UnsubscribeResult(new string[] { "https://example.com/unsubscribe" }, oneClick, findings);
        }

        private static PtrResult Ptr(bool confirmed)
        {
            List<PtrIpResult> ips = new List<PtrIpResult>();
            ips.Add(new PtrIpResult("192.0.2.10", "mail.example.com", confirmed));

            List<DeliverabilityFinding> findings = new List<DeliverabilityFinding>();
            if (!confirmed)
            {
                findings.Add(new DeliverabilityFinding(
                    "ptr.not-forward-confirmed",
                    DeliverabilitySeverity.Error,
                    "The reverse lookup is not forward-confirmed.",
                    "PTR 192.0.2.10 -> mail.example.com",
                    GoogleSource));
            }

            return new PtrResult(ips, findings);
        }

        private static DeliverabilityFinding FindingOf(ReadinessReport report, string evidence)
        {
            for (int i = 0; i < report.Findings.Count; i++)
            {
                if (string.Equals(report.Findings[i].Evidence, evidence, StringComparison.Ordinal))
                {
                    return report.Findings[i];
                }
            }
            throw new InvalidOperationException("No finding with the evidence " + evidence + ".");
        }

        private static RequirementStatus StatusOf(ProviderReadiness provider, string id)
        {
            for (int i = 0; i < provider.Requirements.Count; i++)
            {
                if (string.Equals(provider.Requirements[i].Id, id, StringComparison.Ordinal))
                {
                    return provider.Requirements[i].Status;
                }
            }
            throw new InvalidOperationException("No requirement with the id " + id + ".");
        }
    }
}
