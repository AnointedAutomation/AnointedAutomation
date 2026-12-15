// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Deliverability.TenDlc;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests.TenDlc
{
    /// <summary>
    /// Covers #843: the 10DLC campaign-registration preflight. Every test reads the embedded rules table or an in-memory
    /// one, and every draft comes from a fixture on disk or from the complete charity fixture with one field changed,
    /// so no test touches the network and two runs give the same findings.
    /// </summary>
    public class TenDlcPreflightTests
    {
        private const string SampleMissingOptOut0 = "Grace Community Church: Sunday service starts at 9:00 AM.";
        private const string SampleMissingOptOut1 = "Grace Community Church reminder: the food pantry opens at 10 AM today.";
        private const string SampleMissingOptOut2 = "Grace Community Church: your giving receipt is ready at https://grace.example.org/receipts.";
        private const string SampleOptOutNoUrl0 = "Grace Community Church: Sunday service starts at 9:00 AM. Reply STOP to opt out.";
        private const string SampleOptOutNoUrl1 = "Grace Community Church reminder: the food pantry opens at 10 AM today. Reply STOP to opt out.";
        private const string SampleOptOutNoUrl2 = "Grace Community Church: your giving receipt is ready. Reply STOP to opt out.";

        private const string TwoRuleTable = """
        {
          "parameters": {
            "minDescriptionLength": 40,
            "minSamples": 2,
            "maxSamples": 5,
            "shortenerHosts": ["bit.ly"],
            "marketingKeywords": ["sale"],
            "optOutPattern": "\\b(reply|text)\\b.{0,20}\\b(stop|end|cancel|unsubscribe|quit)\\b"
          },
          "rules": [
            { "code": "campaign.terms-missing", "severity": "warning", "enabled": false, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" },
            { "code": "campaign.frequency-missing", "severity": "error", "enabled": true, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" }
          ]
        }
        """;

        private const string UnknownRuleTable = """
        {
          "parameters": {
            "minDescriptionLength": 40,
            "minSamples": 2,
            "maxSamples": 5,
            "shortenerHosts": ["bit.ly"],
            "marketingKeywords": ["sale"],
            "optOutPattern": "\\b(reply|text)\\b.{0,20}\\b(stop|end|cancel|unsubscribe|quit)\\b"
          },
          "rules": [
            { "code": "campaign.not-a-rule", "severity": "error", "enabled": true, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" }
          ]
        }
        """;

        private const string UnknownKeyTable = """
        {
          "parameters": {
            "minDescriptionLength": 40,
            "minSamples": 2,
            "maxSamples": 5,
            "shortenerHosts": ["bit.ly"],
            "marketingKeywords": ["sale"],
            "optOutPattern": "\\b(reply|text)\\b.{0,20}\\b(stop|end|cancel|unsubscribe|quit)\\b",
            "extraParameter": 1
          },
          "rules": [
            { "code": "campaign.terms-missing", "severity": "warning", "enabled": true, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" }
          ]
        }
        """;

        private static readonly TenDlcPreflight Default = TenDlcPreflight.LoadDefault();

        /// <summary>
        /// Proves the complete charity registration from the shared fixture is ready to submit with no finding at all,
        /// so the fixture is a clean baseline for the one-defect tests.
        /// </summary>
        [Fact]
        public void CompleteCharity_NoErrors()
        {
            TenDlcResult result = Default.Check(Complete());

            Assert.True(result.ReadyToSubmit);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves the embedded table loads from the resource with every rule, so a rule cannot be dropped from the
        /// package without a test noticing.
        /// </summary>
        [Fact]
        public void DefaultTable_ReadsEveryRule()
        {
            Assert.Equal(22, Default.RuleCount);
        }

        /// <summary>Proves a draft that names no use case is a <c>campaign.use-case-missing</c> error.</summary>
        [Fact]
        public void UseCaseMissing_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.UseCase = CampaignUseCase.None));

            DeliverabilityFinding finding = Only(result, "campaign.use-case-missing");
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.False(result.ReadyToSubmit);
        }

        /// <summary>Proves a description shorter than the table's minimum is a <c>campaign.description-vague</c> error.</summary>
        [Fact]
        public void DescriptionVague_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.Description = "We send texts."));

            Only(result, "campaign.description-vague");
        }

        /// <summary>Proves a long description that never names the brand is a <c>campaign.description-vague</c> error.</summary>
        [Fact]
        public void DescriptionWithoutBrand_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.Description = "Weekly service reminders and giving updates for the members of the parish who asked for texts."));

            DeliverabilityFinding finding = Only(result, "campaign.description-vague");
            Assert.Contains("Grace Community Church", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves fewer samples than the table's minimum is a <c>campaign.samples-too-few</c> error.</summary>
        [Fact]
        public void SamplesTooFew_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.SampleMessages = new List<string>
            {
                "Grace Community Church: your giving receipt is ready at https://grace.example.org/receipts. Reply STOP to opt out."
            }));

            DeliverabilityFinding finding = Only(result, "campaign.samples-too-few");
            Assert.Equal("sample messages: 1", finding.Evidence);
        }

        /// <summary>Proves more samples than the table's maximum is a <c>campaign.samples-too-many</c> warning.</summary>
        [Fact]
        public void SamplesTooMany_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft =>
            {
                draft.SampleMessages.Add("Grace Community Church: Sunday service starts at 9:00 AM. Reply STOP to opt out.");
                draft.SampleMessages.Add("Grace Community Church reminder: the food pantry opens at 10 AM today. Reply STOP to opt out.");
                draft.SampleMessages.Add("Grace Community Church: your giving receipt is ready at https://grace.example.org/receipts. Reply STOP to opt out.");
            }));

            DeliverabilityFinding finding = Only(result, "campaign.samples-too-many");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
            Assert.Equal("sample messages: 6", finding.Evidence);
            Assert.True(result.ReadyToSubmit);
        }

        /// <summary>Proves a sample message without the brand name is a <c>campaign.sample-missing-brand</c> error.</summary>
        [Fact]
        public void SampleMissingBrand_Reported()
        {
            TenDlcResult result = Default.Check(Load("defect-sample-missing-brand.json"));

            Only(result, "campaign.sample-missing-brand");
        }

        /// <summary>Proves the per-sample finding points at the offending line with its index, <c>sample[1]: ...</c>.</summary>
        [Fact]
        public void SampleMissingBrand_ReportsSampleIndex()
        {
            TenDlcResult result = Default.Check(Load("defect-sample-missing-brand.json"));

            DeliverabilityFinding finding = Only(result, "campaign.sample-missing-brand");
            Assert.True(finding.Evidence.StartsWith("sample[1]: ", StringComparison.Ordinal), finding.Evidence);
        }

        /// <summary>Proves samples with no opt-out wording are a <c>campaign.sample-missing-opt-out</c> error.</summary>
        [Fact]
        public void SampleMissingOptOut_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.SampleMessages = new List<string>
            {
                SampleMissingOptOut0,
                SampleMissingOptOut1,
                SampleMissingOptOut2
            }));

            Only(result, "campaign.sample-missing-opt-out");
        }

        /// <summary>Proves a sample that links through a public shortener is a <c>campaign.public-shortener</c> error.</summary>
        [Fact]
        public void PublicShortener_Reported()
        {
            TenDlcResult result = Default.Check(Load("defect-shortener.json"));

            DeliverabilityFinding finding = Only(result, "campaign.public-shortener");
            Assert.Contains("bit.ly", finding.Evidence, StringComparison.Ordinal);
        }

        /// <summary>Proves a marketing phrase in a sample of a charity campaign is a <c>campaign.sample-use-case-mismatch</c> warning.</summary>
        [Fact]
        public void SampleUseCaseMismatch_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.SampleMessages[0] = "Grace Community Church: bring this coupon to the Sunday sale. Reply STOP to opt out."));

            DeliverabilityFinding finding = Only(result, "campaign.sample-use-case-mismatch");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
        }

        /// <summary>Proves a URL in a sample that the draft says has no links is a <c>campaign.links-undeclared</c> error.</summary>
        [Fact]
        public void LinksUndeclared_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.MessagesContainLinks = false));

            DeliverabilityFinding finding = Only(result, "campaign.links-undeclared");
            Assert.True(finding.Evidence.StartsWith("sample[2]: ", StringComparison.Ordinal), finding.Evidence);
        }

        /// <summary>Proves a draft that declares links with no URL in any sample is a <c>campaign.links-not-in-samples</c> warning.</summary>
        [Fact]
        public void LinksNotInSamples_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.SampleMessages = new List<string>
            {
                SampleOptOutNoUrl0,
                SampleOptOutNoUrl1,
                SampleOptOutNoUrl2
            }));

            Only(result, "campaign.links-not-in-samples");
        }

        /// <summary>Proves verbal or unnamed opt-in without written evidence is a <c>campaign.opt-in-unproven</c> error.</summary>
        [Fact]
        public void OptInUnproven_Reported()
        {
            TenDlcResult verbal = Default.Check(Defect(draft =>
            {
                draft.OptInMethod = OptInMethod.Verbal;
                draft.OptInEvidence = null;
            }));
            Only(verbal, "campaign.opt-in-unproven");

            TenDlcResult none = Default.Check(Defect(draft =>
            {
                draft.OptInMethod = OptInMethod.None;
                draft.OptInEvidence = null;
            }));
            Only(none, "campaign.opt-in-unproven");
        }

        /// <summary>Proves an opt-out keyword list without STOP is a <c>campaign.opt-out-keywords</c> error.</summary>
        [Fact]
        public void OptOutKeywords_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.OptOutKeywords = new List<string> { "UNSUBSCRIBE" }));

            DeliverabilityFinding finding = Only(result, "campaign.opt-out-keywords");
            Assert.Equal("UNSUBSCRIBE", finding.Evidence);
        }

        /// <summary>Proves a help keyword list without HELP is a <c>campaign.help-missing</c> error.</summary>
        [Fact]
        public void HelpMissing_Reported()
        {
            TenDlcResult keywords = Default.Check(Defect(draft => draft.HelpKeywords = new List<string> { "INFO" }));
            Only(keywords, "campaign.help-missing");

            TenDlcResult response = Default.Check(Defect(draft => draft.HelpResponse = "Call the office at 555-0100."));
            DeliverabilityFinding finding = Only(response, "campaign.help-missing");
            Assert.Contains("brand", finding.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Proves a draft with no message frequency is a <c>campaign.frequency-missing</c> error.</summary>
        [Fact]
        public void FrequencyMissing_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.MessageFrequency = null));

            Only(result, "campaign.frequency-missing");
        }

        /// <summary>Proves a draft with no privacy policy URL is a <c>campaign.privacy-missing</c> error.</summary>
        [Fact]
        public void PrivacyMissing_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.PrivacyPolicyUrl = null));

            Only(result, "campaign.privacy-missing");
        }

        /// <summary>Proves an http privacy policy URL is a <c>campaign.url-not-https</c> error.</summary>
        [Fact]
        public void UrlNotHttps_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.PrivacyPolicyUrl = "http://grace.example.org/privacy"));

            DeliverabilityFinding finding = Only(result, "campaign.url-not-https");
            Assert.Equal("http://grace.example.org/privacy", finding.Evidence);
        }

        /// <summary>Proves privacy policy text without the SMS data-sharing statement is a <c>campaign.privacy-no-sms-statement</c> error.</summary>
        [Fact]
        public void PrivacyNoSmsStatement_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.PrivacyPolicyText = "We collect names and email addresses for church records."));

            Only(result, "campaign.privacy-no-sms-statement");
        }

        /// <summary>Proves a missing privacy policy text is a <c>campaign.privacy-text-not-supplied</c> info note, not an error.</summary>
        [Fact]
        public void PrivacyTextNotSupplied_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.PrivacyPolicyText = null));

            DeliverabilityFinding finding = Only(result, "campaign.privacy-text-not-supplied");
            Assert.Equal(DeliverabilitySeverity.Info, finding.Severity);
            Assert.True(result.ReadyToSubmit);
        }

        /// <summary>Proves a draft with no terms URL is a <c>campaign.terms-missing</c> warning.</summary>
        [Fact]
        public void TermsMissing_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.TermsUrl = null));

            DeliverabilityFinding finding = Only(result, "campaign.terms-missing");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
        }

        /// <summary>Proves a charity campaign without an EIN is a <c>campaign.charity-needs-ein</c> error.</summary>
        [Fact]
        public void CharityNeedsEin_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.Ein = null));

            Only(result, "campaign.charity-needs-ein");
        }

        /// <summary>Proves a draft that flags prohibited content is a <c>campaign.prohibited-content</c> error.</summary>
        [Fact]
        public void ProhibitedContent_Reported()
        {
            TenDlcResult result = Default.Check(Load("defect-prohibited-content.json"));

            DeliverabilityFinding finding = Only(result, "campaign.prohibited-content");
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
        }

        /// <summary>Proves a draft that flags age-gated content is a <c>campaign.age-gated</c> warning.</summary>
        [Fact]
        public void AgeGated_Reported()
        {
            TenDlcResult result = Default.Check(Defect(draft => draft.AgeGatedContent = true));

            DeliverabilityFinding finding = Only(result, "campaign.age-gated");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
        }

        /// <summary>Proves the JSON loader rejects an unknown field, so a typo in a draft never becomes an empty value.</summary>
        [Fact]
        public void UnknownField_LoaderThrows()
        {
            string json = FixtureText("charity-complete.json").Replace(
                "\"prohibitedContent\": false",
                "\"prohibitedContent\": false,\n  \"unknownField\": true",
                StringComparison.Ordinal);

            Assert.Throws<JsonException>(() => CampaignRegistrationJson.Load(json));
        }

        /// <summary>Proves the JSON loader rejects a use case that names no member.</summary>
        [Fact]
        public void BadUseCase_LoaderThrows()
        {
            string json = FixtureText("charity-complete.json").Replace("\"useCase\": \"Charity\"", "\"useCase\": \"Telepathy\"", StringComparison.Ordinal);

            Assert.Throws<JsonException>(() => CampaignRegistrationJson.Load(json));
        }

        /// <summary>Proves the JSON loader rejects a draft that leaves out a required field.</summary>
        [Fact]
        public void MissingRequiredField_LoaderThrows()
        {
            string json = FixtureText("charity-complete.json").Replace("\"optInMethod\": \"WebForm\",", string.Empty, StringComparison.Ordinal);

            Assert.Throws<JsonException>(() => DefaultCheck(json));
        }

        /// <summary>Proves a custom table can disable a rule, so a maintainer can relax one check without a release.</summary>
        [Fact]
        public void CustomTable_DisabledRule_NotReported()
        {
            TenDlcPreflight custom = PreflightFrom(TwoRuleTable);
            TenDlcResult result = custom.Check(Defect(draft => draft.TermsUrl = null));

            Assert.Empty(result.Findings);
        }

        /// <summary>Proves a table that names a code without a check is rejected when it loads, never silently skipped.</summary>
        [Fact]
        public void UnknownRuleCode_Throws()
        {
            Assert.Throws<InvalidDataException>(() => PreflightFrom(UnknownRuleTable));
        }

        /// <summary>Proves a table with an unknown key is rejected when it loads, so a misspelled parameter never falls back.</summary>
        [Fact]
        public void UnknownParameterKey_Throws()
        {
            Assert.Throws<InvalidDataException>(() => PreflightFrom(UnknownKeyTable));
        }

        /// <summary>Proves a table that is not JSON is logged at Warning with the exception before it is rejected.</summary>
        [Fact]
        public void TableThatIsNotJson_IsLoggedAtWarning_AndThrows()
        {
            using LogStoreCapture capture = LogStoreCapture.Start();

            Assert.Throws<InvalidDataException>(() => PreflightFrom("{ this is not json"));

            Assert.True(capture.Contains(MessageType.Warning, "The 10DLC rules table is not valid JSON"));
            Assert.Contains("Json", capture.OfLevel(MessageType.Warning)[0].ExceptionType, StringComparison.Ordinal);
        }

        /// <summary>Proves two runs over the same draft give the same findings, in the same order.</summary>
        [Fact]
        public void SameInput_IdenticalFindingsTwice()
        {
            CampaignRegistration sequence = Defect(draft =>
            {
                draft.Ein = null;
                draft.TermsUrl = null;
                draft.AgeGatedContent = true;
            });

            TenDlcResult first = Default.Check(sequence);
            TenDlcResult second = Default.Check(sequence);

            Assert.Equal(first.Findings.Count, second.Findings.Count);
            for (int i = 0; i < first.Findings.Count; i++)
            {
                Assert.Equal(first.Findings[i].Code, second.Findings[i].Code);
                Assert.Equal(first.Findings[i].Evidence, second.Findings[i].Evidence);
                Assert.Equal(first.Findings[i].Severity, second.Findings[i].Severity);
            }
        }

        /// <summary>Reads the complete charity fixture.</summary>
        /// <returns>The registration.</returns>
        private static CampaignRegistration Complete()
        {
            return Load("charity-complete.json");
        }

        /// <summary>Checks one fixture with the default table, for a loader assertion.</summary>
        /// <param name="json">The JSON text.</param>
        /// <returns>Unused; the call throws before it returns when the loader rejects the text.</returns>
        private static TenDlcResult DefaultCheck(string json)
        {
            return Default.Check(CampaignRegistrationJson.Load(json));
        }

        /// <summary>Reads and checks one fixture file.</summary>
        /// <param name="name">The fixture file name.</param>
        /// <returns>The registration.</returns>
        private static CampaignRegistration Load(string name)
        {
            return CampaignRegistrationJson.Load(FixtureText(name));
        }

        /// <summary>Reads one fixture file from the test output folder.</summary>
        /// <param name="name">The fixture file name.</param>
        /// <returns>The JSON text.</returns>
        private static string FixtureText(string name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "TenDlc", "Fixtures", name);
            Assert.True(File.Exists(path), "Expected fixture " + path + ".");
            return File.ReadAllText(path);
        }

        /// <summary>Copies the complete charity draft, applies one change and builds the registration.</summary>
        /// <param name="change">The one field to change.</param>
        /// <returns>The changed registration.</returns>
        private static CampaignRegistration Defect(Action<Draft> change)
        {
            CampaignRegistration source = Complete();
            Draft draft = new Draft();
            draft.BrandLegalName = source.BrandLegalName;
            draft.Ein = source.Ein;
            draft.UseCase = source.UseCase;
            draft.Description = source.Description;
            draft.SampleMessages = new List<string>(source.SampleMessages);
            draft.OptInMethod = source.OptInMethod;
            draft.OptInEvidence = source.OptInEvidence;
            draft.OptOutKeywords = new List<string>(source.OptOutKeywords);
            draft.HelpKeywords = new List<string>(source.HelpKeywords);
            draft.HelpResponse = source.HelpResponse;
            draft.MessageFrequency = source.MessageFrequency;
            draft.PrivacyPolicyUrl = source.PrivacyPolicyUrl;
            draft.PrivacyPolicyText = source.PrivacyPolicyText;
            draft.TermsUrl = source.TermsUrl;
            draft.MessagesContainLinks = source.MessagesContainLinks;
            draft.MessagesContainPhoneNumbers = source.MessagesContainPhoneNumbers;
            draft.AgeGatedContent = source.AgeGatedContent;
            draft.ProhibitedContent = source.ProhibitedContent;
            change(draft);
            return draft.Build();
        }

        /// <summary>Loads a rules table from JSON text.</summary>
        /// <param name="json">The table JSON.</param>
        /// <returns>The preflight.</returns>
        private static TenDlcPreflight PreflightFrom(string json)
        {
            using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            return TenDlcPreflight.Load(stream);
        }

        /// <summary>Asserts a result holds exactly one finding and that it carries the expected code.</summary>
        /// <param name="result">The result.</param>
        /// <param name="code">The expected code.</param>
        /// <returns>The finding.</returns>
        private static DeliverabilityFinding Only(TenDlcResult result, string code)
        {
            Assert.Single(result.Findings);
            DeliverabilityFinding finding = result.Findings[0];
            Assert.Equal(code, finding.Code);
            Assert.False(string.IsNullOrWhiteSpace(finding.DocUrl));
            return finding;
        }

        /// <summary>A mutable copy of the complete charity draft, so one field can be changed for a test.</summary>
        private sealed class Draft
        {
            /// <summary>The brand legal name.</summary>
            public string BrandLegalName { get; set; } = string.Empty;

            /// <summary>The EIN, or null.</summary>
            public string? Ein { get; set; }

            /// <summary>The use case.</summary>
            public CampaignUseCase UseCase { get; set; }

            /// <summary>The description.</summary>
            public string Description { get; set; } = string.Empty;

            /// <summary>The sample messages.</summary>
            public List<string> SampleMessages { get; set; } = new List<string>();

            /// <summary>The opt-in method.</summary>
            public OptInMethod OptInMethod { get; set; }

            /// <summary>The opt-in evidence, or null.</summary>
            public string? OptInEvidence { get; set; }

            /// <summary>The opt-out keywords.</summary>
            public List<string> OptOutKeywords { get; set; } = new List<string>();

            /// <summary>The help keywords.</summary>
            public List<string> HelpKeywords { get; set; } = new List<string>();

            /// <summary>The help response, or null.</summary>
            public string? HelpResponse { get; set; }

            /// <summary>The message frequency, or null.</summary>
            public string? MessageFrequency { get; set; }

            /// <summary>The privacy policy URL, or null.</summary>
            public string? PrivacyPolicyUrl { get; set; }

            /// <summary>The privacy policy text, or null.</summary>
            public string? PrivacyPolicyText { get; set; }

            /// <summary>The terms URL, or null.</summary>
            public string? TermsUrl { get; set; }

            /// <summary>True when the messages contain links.</summary>
            public bool MessagesContainLinks { get; set; }

            /// <summary>True when the messages contain phone numbers.</summary>
            public bool MessagesContainPhoneNumbers { get; set; }

            /// <summary>True when the messages carry age-gated content.</summary>
            public bool AgeGatedContent { get; set; }

            /// <summary>True when the campaign carries prohibited content.</summary>
            public bool ProhibitedContent { get; set; }

            /// <summary>Builds the immutable registration.</summary>
            /// <returns>The registration.</returns>
            public CampaignRegistration Build()
            {
                return new CampaignRegistration
                {
                    BrandLegalName = BrandLegalName,
                    Ein = Ein,
                    UseCase = UseCase,
                    Description = Description,
                    SampleMessages = SampleMessages.AsReadOnly(),
                    OptInMethod = OptInMethod,
                    OptInEvidence = OptInEvidence,
                    OptOutKeywords = OptOutKeywords.AsReadOnly(),
                    HelpKeywords = HelpKeywords.AsReadOnly(),
                    HelpResponse = HelpResponse,
                    MessageFrequency = MessageFrequency,
                    PrivacyPolicyUrl = PrivacyPolicyUrl,
                    PrivacyPolicyText = PrivacyPolicyText,
                    TermsUrl = TermsUrl,
                    MessagesContainLinks = MessagesContainLinks,
                    MessagesContainPhoneNumbers = MessagesContainPhoneNumbers,
                    AgeGatedContent = AgeGatedContent,
                    ProhibitedContent = ProhibitedContent
                };
            }
        }
    }
}
