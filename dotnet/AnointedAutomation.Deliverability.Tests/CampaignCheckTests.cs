// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Deliverability.Checks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #843: the 10DLC campaign preflight reads its rules from a table and checks every field.</summary>
    public class CampaignCheckTests
    {
        /// <summary>Proves the embedded rules table loads with every field the checks read.</summary>
        [Fact]
        public void Rules_DefaultTable_IsLoadedFromTheEmbeddedResource()
        {
            CampaignRules rules = CampaignRules.Default;

            Assert.Equal(40, rules.MinimumDescriptionLength);
            Assert.Equal(2, rules.MinimumSampleMessages);
            Assert.Equal(8, rules.MaximumMessagesPerMonth);
            Assert.Contains("bit.ly", rules.PublicShorteners);
            Assert.Contains(rules.UseCases, useCase => string.Equals(useCase.Name, "Marketing", StringComparison.Ordinal));
        }

        /// <summary>Proves a complete campaign passes and reports the info finding.</summary>
        [Fact]
        public void Check_CompleteCampaign_IsValid()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready());

            Assert.True(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "campaign.valid", StringComparison.Ordinal));
        }

        /// <summary>Proves a short description is an error that states the length in characters.</summary>
        [Fact]
        public void Check_ShortDescription_ReportsTooShort()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(description: "Too short"));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.description.too-short", StringComparison.Ordinal));
            Assert.Equal("9 characters", finding.Evidence);
        }

        /// <summary>Proves a description made of vague words is a warning that quotes it, because the carriers cannot review it.</summary>
        [Fact]
        public void Check_VagueDescription_ReportsVague()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(description: "Updates and news for all our members."));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.description.vague", StringComparison.Ordinal));
            Assert.Equal("Updates and news for all our members.", finding.Evidence);
        }

        /// <summary>Proves a public link shortener in a sample is named in a warning, because the destination is hidden.</summary>
        [Fact]
        public void Check_PublicShortener_ReportsShortener()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(
                samples: new List<string>
                {
                    "Grace Chapel: sign up at https://bit.ly/chapel. Reply HELP, STOP to opt out.",
                    "Grace Chapel: event tonight. Reply HELP, STOP to opt out.",
                }));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.shortener.public", StringComparison.Ordinal));
            Assert.Equal("bit.ly", finding.Evidence);
        }

        /// <summary>Proves an empty brand is an error, since the carriers need a brand for the registration.</summary>
        [Fact]
        public void Check_NoBrand_ReportsBrandMissing()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(brand: " "));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "campaign.brand.missing", StringComparison.Ordinal));
        }

        /// <summary>Proves a sample message that does not name the brand is a warning that quotes the sample.</summary>
        [Fact]
        public void Check_SampleWithoutBrand_ReportsBrandSample()
        {
            const string sample = "Event tonight at 6pm. Reply HELP, STOP to opt out.";

            DeliverabilityReport report = CampaignCheck.Check(Ready(samples: new List<string> { sample }));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.brand.sample", StringComparison.Ordinal));
            Assert.Equal(sample, finding.Evidence);
        }

        /// <summary>Proves a use case outside the table is an error that names it.</summary>
        [Fact]
        public void Check_UnknownUseCase_ReportsInvalid()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(useCase: "Astrology"));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.use-case.invalid", StringComparison.Ordinal));
            Assert.Equal("Astrology", finding.Evidence);
        }

        /// <summary>Proves a description that says nothing about the use case is a mismatch warning.</summary>
        [Fact]
        public void Check_DescriptionOffUseCase_ReportsMismatch()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(
                description: "Weekly messages about the weather forecast for the whole county."));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "campaign.use-case.mismatch", StringComparison.Ordinal));
        }

        /// <summary>Proves fewer than two sample messages is an error, as the carriers require samples.</summary>
        [Fact]
        public void Check_OneSample_ReportsSamplesMissing()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(samples: new List<string> { "Grace Chapel: Reply HELP, STOP to opt out." }));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.samples.missing", StringComparison.Ordinal));
            Assert.Equal("1 messages", finding.Evidence);
        }

        /// <summary>Proves a sample without an opt-out instruction is an error that quotes the sample.</summary>
        [Fact]
        public void Check_SampleWithoutOptOut_ReportsOptOut()
        {
            const string sample = "Grace Chapel: service at 10am. Reply HELP for help.";

            DeliverabilityReport report = CampaignCheck.Check(Ready(samples: new List<string> { sample }));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.sample.opt-out", StringComparison.Ordinal));
            Assert.Equal(sample, finding.Evidence);
        }

        /// <summary>Proves a sample without a HELP instruction is a warning, the carrier help requirement.</summary>
        [Fact]
        public void Check_SampleWithoutHelp_ReportsHelp()
        {
            const string sample = "Grace Chapel: service at 10am. Reply STOP to opt out.";

            DeliverabilityReport report = CampaignCheck.Check(Ready(samples: new List<string> { sample }));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.sample.help", StringComparison.Ordinal));
            Assert.Equal(sample, finding.Evidence);
        }

        /// <summary>Proves a verbal or implied opt-in is an error that quotes the phrase, because consent must be express.</summary>
        [Fact]
        public void Check_VerbalOptIn_ReportsVerbal()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(optIn: "We may text you because you are an existing customer."));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.opt-in.verbal", StringComparison.Ordinal));
            Assert.Equal("we may text you", finding.Evidence);
        }

        /// <summary>Proves a campaign without a privacy policy URL is an error, not a warning.</summary>
        [Fact]
        public void Check_NoPrivacyUrl_ReportsMissing()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(privacy: null));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "campaign.privacy.missing", StringComparison.Ordinal));
            Assert.False(report.Passed);
        }

        /// <summary>Proves a privacy policy URL on plain http is an error, because the carriers expect https.</summary>
        [Fact]
        public void Check_HttpPrivacyUrl_ReportsInsecure()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(privacy: "http://example.com/privacy"));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.privacy.insecure", StringComparison.Ordinal));
            Assert.Equal("http://example.com/privacy", finding.Evidence);
        }

        /// <summary>Proves a missing SMS data-sharing statement is a warning, the carrier privacy requirement.</summary>
        [Fact]
        public void Check_NoDataSharingStatement_ReportsMissing()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(dataSharing: null));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.data-sharing.missing", StringComparison.Ordinal));
            Assert.Equal("dataSharingStatement", finding.Evidence);
        }

        /// <summary>Proves a frequency with no cadence is a warning, because the registration must say how often.</summary>
        [Fact]
        public void Check_NoFrequency_ReportsMissing()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(frequency: "often"));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.frequency.missing", StringComparison.Ordinal));
            Assert.Equal("often", finding.Evidence);
        }

        /// <summary>Proves a frequency above the table maximum is a warning that quotes it.</summary>
        [Fact]
        public void Check_ExcessiveFrequency_ReportsExcessive()
        {
            DeliverabilityReport report = CampaignCheck.Check(Ready(frequency: "Up to 20 messages per month."));

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "campaign.frequency.excessive", StringComparison.Ordinal));
            Assert.Equal("Up to 20 messages per month.", finding.Evidence);
        }

        /// <summary>Proves a custom rules table changes the outcome, so the thresholds are data and not hard-coded.</summary>
        [Fact]
        public void Check_CustomRulesTable_IsRead()
        {
            CampaignRules strict = CampaignRules.Load(
                "{\"minimumDescriptionLength\": 200, \"minimumSampleMessages\": 5, \"minimumOptInLength\": 20,"
                + " \"maximumMessagesPerMonth\": 8, \"vagueTerms\": [], \"publicShorteners\": [],"
                + " \"verbalOptInPhrases\": [], \"optOutKeywords\": [\"stop\"], \"helpKeywords\": [\"help\"],"
                + " \"frequencyWords\": [\"per month\"], \"dataSharingPhrases\": [\"mobile information\"],"
                + " \"useCases\": [{\"name\": \"Marketing\", \"descriptionKeywords\": [\"prayer\"]}]}");

            DeliverabilityReport report = CampaignCheck.Check(Ready(), strict);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "campaign.description.too-short", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "campaign.samples.missing", StringComparison.Ordinal));
        }

        /// <summary>Proves invalid rules JSON is rejected with a clear error instead of being guessed.</summary>
        [Fact]
        public void Load_InvalidJson_Throws()
        {
            Assert.Throws<ArgumentException>(() => CampaignRules.Load("{ not json"));
        }

        private static CampaignRegistration Ready(
            string brand = "Grace Chapel",
            string useCase = "Marketing",
            string description = "Weekly prayer reminders and event notices for our congregation.",
            IReadOnlyList<string>? samples = null,
            string optIn = "Members text JOIN to 55555 and agree to receive weekly reminders.",
            string? privacy = "https://example.com/privacy",
            string? frequency = "Up to 4 messages per month.",
            string? dataSharing = "We do not share mobile information with third parties.")
        {
            IReadOnlyList<string> actualSamples;
            if (samples == null)
            {
                actualSamples = new List<string>
                {
                    "Grace Chapel: service at 10am. Reply HELP for help, STOP to opt out.",
                    "Grace Chapel: event tonight at 6pm. Reply HELP for help, STOP to opt out.",
                };
            }
            else
            {
                actualSamples = samples;
            }

            return new CampaignRegistration(
                brand,
                useCase,
                description,
                actualSamples,
                optIn,
                privacy,
                frequency,
                dataSharing);
        }
    }
}
