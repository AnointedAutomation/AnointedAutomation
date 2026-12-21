// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Deliverability.TenDlc
{
    /// <summary>
    /// The 10DLC campaign-registration preflight: it validates a US A2P campaign registration draft before it is
    /// submitted to a registry or carrier, and returns typed findings instead of throwing for an ordinary audit
    /// outcome. The rules are a data table, <c>tendlc-rules.json</c>, embedded in this package, because carrier
    /// requirements change: every rule carries the <c>source</c> that explains it and the <c>lastVerified</c> date a
    /// maintainer must update after checking it again.
    /// <para>
    /// Nothing is fetched and no registry is called. The preflight is offline by design, so it can run in CI and in a
    /// test without a network. The table's parameters (the minimum description length, the sample limits, the
    /// shortener hosts, the marketing keywords and the opt-out pattern) are read from the table, never hard-coded.
    /// </para>
    /// </summary>
    public sealed class TenDlcPreflight
    {
        /// <summary>The resource name the rules table is embedded under.</summary>
        internal const string ResourceName = "AnointedAutomation.Deliverability.tendlc-rules.json";

        private const string SampleMessagePrefix = "Sample message ";

        private const string TenDlcRulePrefix = "The 10DLC rule ";

        private static readonly Dictionary<string, RuleCheck> Evaluators = CreateEvaluators();

        private static readonly RegexOptions MatchOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(100);

        private static readonly JsonSerializerOptions TableOptions = CreateTableOptions();

        private readonly Regex _bareHost;

        private readonly Regex _optOutPattern;

        private readonly TenDlcParameters _parameters;

        private readonly Regex _privacyStatement;

        private readonly Regex _privacyStatementSwapped;

        private readonly IReadOnlyList<TenDlcRule> _rules;

        private readonly Regex _schemeUrl;

        /// <summary>Loads and validates a rules table. Only <see cref="Load"/> and <see cref="LoadDefault"/> call it.</summary>
        /// <param name="table">The parsed table.</param>
        /// <exception cref="InvalidDataException">
        /// A parameter is missing or out of range, a regular expression does not compile, a rule names no severity, no
        /// source or no verified date, a code is listed twice, or a code has no check.
        /// </exception>
        private TenDlcPreflight(TableFile table)
        {
            if (table.Parameters == null)
            {
                throw new InvalidDataException("The 10DLC rules table has no parameters.");
            }
            if (table.Rules == null || table.Rules.Count == 0)
            {
                throw new InvalidDataException("The 10DLC rules table lists no rules.");
            }

            _parameters = ReadParameters(table.Parameters);
            _rules = ReadRules(table.Rules);
            _optOutPattern = Compile(_parameters.OptOutPattern, "optOutPattern");
            _schemeUrl = new Regex("\\bhttps?://[^\\s]+", MatchOptions, MatchTimeout);
            _bareHost = new Regex("\\b[a-z0-9-]+(\\.[a-z0-9-]+)+/[^\\s]*", MatchOptions, MatchTimeout);
            _privacyStatement = new Regex("(mobile|phone|sms|text).{0,80}\\b(not|never)\\b.{0,40}\\b(share|shared|sold|sell)", MatchOptions, MatchTimeout);
            _privacyStatementSwapped = new Regex("\\b(share|shared|sold|sell)\\b.{0,40}\\b(not|never)\\b.{0,80}(mobile|phone|sms|text)", MatchOptions, MatchTimeout);
        }

        /// <summary>The number of rules the loaded table holds, enabled or not.</summary>
        internal int RuleCount { get { return _rules.Count; } }

        /// <summary>Checks a campaign registration draft and returns the findings, sorted deterministically.</summary>
        /// <param name="registration">The draft to check.</param>
        /// <returns>
        /// The findings and whether the draft is ready to submit. No finding is thrown: every defect is a finding.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="registration"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// A list the registration must supply is null.
        /// </exception>
        public TenDlcResult Check(CampaignRegistration registration)
        {
            if (registration == null)
            {
                throw new ArgumentNullException(nameof(registration));
            }
            if (registration.SampleMessages == null)
            {
                throw new ArgumentException("The campaign registration must supply sample messages.", nameof(registration));
            }
            if (registration.OptOutKeywords == null)
            {
                throw new ArgumentException("The campaign registration must supply opt-out keywords.", nameof(registration));
            }
            if (registration.HelpKeywords == null)
            {
                throw new ArgumentException("The campaign registration must supply help keywords.", nameof(registration));
            }

            DeliverabilityReport report = new DeliverabilityReport();
            for (int i = 0; i < _rules.Count; i++)
            {
                TenDlcRule rule = _rules[i];
                if (!rule.Enabled)
                {
                    continue;
                }
                Evaluators[rule.Code](this, rule, registration, report);
            }
            return new TenDlcResult(report.Findings);
        }

        /// <summary>Loads a rules table from JSON. A caller can swap in a custom table, for example to disable a rule.</summary>
        /// <param name="rulesJson">The table JSON.</param>
        /// <returns>The preflight.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rulesJson"/> is null.</exception>
        /// <exception cref="InvalidDataException">
        /// The text is not valid JSON, names an unknown key, gives a rule no usable severity, source or verified date,
        /// lists a code twice, names a code without a check, or holds a pattern that does not compile.
        /// </exception>
        public static TenDlcPreflight Load(Stream rulesJson)
        {
            if (rulesJson == null)
            {
                throw new ArgumentNullException(nameof(rulesJson));
            }

            TableFile? table;
            try
            {
                table = JsonSerializer.Deserialize<TableFile>(rulesJson, TableOptions);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("The 10DLC rules table is not valid JSON for this package.", ex);
                throw new InvalidDataException("The 10DLC rules table is not valid JSON for this package: " + ex.Message, ex);
            }
            if (table == null)
            {
                throw new InvalidDataException("The 10DLC rules table is empty.");
            }
            return new TenDlcPreflight(table);
        }

        /// <summary>The rules table embedded in this package, with every rule a maintainer last re-verified.</summary>
        /// <returns>The preflight.</returns>
        /// <exception cref="InvalidOperationException">The embedded table is missing from the assembly.</exception>
        public static TenDlcPreflight LoadDefault()
        {
            Assembly assembly = typeof(TenDlcPreflight).Assembly;
            using Stream? stream = assembly.GetManifestResourceStream(ResourceName);
            if (stream == null)
            {
                throw new InvalidOperationException(
                    "The embedded 10DLC rules table '" + ResourceName + "' is missing from " + assembly.GetName().Name + ".");
            }
            return Load(stream);
        }

        /// <summary>Adds one finding for a rule.</summary>
        /// <param name="report">The report the finding goes into.</param>
        /// <param name="rule">The rule that fired; its severity and source decide the finding's.</param>
        /// <param name="message">The human readable explanation.</param>
        /// <param name="evidence">The offending text; never blank.</param>
        private static void Add(DeliverabilityReport report, TenDlcRule rule, string message, string evidence)
        {
            report.Add(new DeliverabilityFinding(rule.Code, rule.Severity, message, evidence, rule.Source));
        }

        /// <summary>Appends one URL after trimming trailing punctuation, skipping a duplicate.</summary>
        /// <param name="urls">The list to append to.</param>
        /// <param name="value">The matched text.</param>
        private static void AddUrl(List<string> urls, string value)
        {
            string trimmed = value.TrimEnd('.', ',', ';', ')', ']', '}', '>', '"', '\'');
            if (trimmed.Length == 0)
            {
                return;
            }
            for (int i = 0; i < urls.Count; i++)
            {
                if (string.Equals(urls[i], trimmed, StringComparison.Ordinal))
                {
                    return;
                }
            }
            urls.Add(trimmed);
        }

        /// <summary>Renders a brand name for a message, so a blank one still gives readable evidence.</summary>
        /// <param name="brand">The brand legal name, or null.</param>
        /// <returns>The trimmed brand name, or <c>(no brand name)</c>.</returns>
        private static string BrandText(string? brand)
        {
            if (string.IsNullOrWhiteSpace(brand))
            {
                return "(no brand name)";
            }
            return brand.Trim();
        }

        /// <summary>Reports one policy URL that is supplied but does not use https.</summary>
        /// <param name="report">The report the findings go into.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="url">The URL, or null when none is supplied.</param>
        /// <param name="label">What the URL is for, for the message.</param>
        private static void CheckPolicyUrl(DeliverabilityReport report, TenDlcRule rule, string? url, string label)
        {
            if (string.IsNullOrWhiteSpace(url) || IsHttps(url))
            {
                return;
            }
            Add(
                report,
                rule,
                "The " + label + " URL " + url.Trim() + " does not use https.",
                url.Trim());
        }

        /// <summary>Compiles a table pattern with the shared options and timeout.</summary>
        /// <param name="pattern">The pattern.</param>
        /// <param name="name">The parameter name, for the error message.</param>
        /// <returns>The regular expression.</returns>
        /// <exception cref="InvalidDataException">The pattern does not compile.</exception>
        private static Regex Compile(string pattern, string name)
        {
            try
            {
                return new Regex(pattern, MatchOptions, MatchTimeout);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("The 10DLC rules table has a " + name + " that is not a valid regular expression.", ex);
                throw new InvalidDataException("The 10DLC rules table has a " + name + " that is not a valid regular expression: " + ex.Message, ex);
            }
        }

        /// <summary>Tells whether a text names the brand, ignoring case.</summary>
        /// <param name="text">The text, or null.</param>
        /// <param name="brand">The brand legal name.</param>
        /// <returns>True when the trimmed brand appears in the text.</returns>
        private static bool ContainsBrand(string? text, string? brand)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(brand))
            {
                return false;
            }
            return text.IndexOf(brand.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Maps every rule code to its check, so a table code without a check is rejected when the table loads.</summary>
        /// <returns>The evaluators, keyed by rule code.</returns>
        private static Dictionary<string, RuleCheck> CreateEvaluators()
        {
            Dictionary<string, RuleCheck> map = new Dictionary<string, RuleCheck>(StringComparer.Ordinal);
            map.Add("campaign.use-case-missing", EvaluateUseCaseMissing);
            map.Add("campaign.description-vague", EvaluateDescriptionVague);
            map.Add("campaign.samples-too-few", EvaluateSamplesTooFew);
            map.Add("campaign.samples-too-many", EvaluateSamplesTooMany);
            map.Add("campaign.sample-missing-brand", EvaluateSampleMissingBrand);
            map.Add("campaign.sample-missing-opt-out", EvaluateSampleMissingOptOut);
            map.Add("campaign.public-shortener", EvaluatePublicShortener);
            map.Add("campaign.sample-use-case-mismatch", EvaluateSampleUseCaseMismatch);
            map.Add("campaign.links-undeclared", EvaluateLinksUndeclared);
            map.Add("campaign.links-not-in-samples", EvaluateLinksNotInSamples);
            map.Add("campaign.opt-in-unproven", EvaluateOptInUnproven);
            map.Add("campaign.opt-out-keywords", EvaluateOptOutKeywords);
            map.Add("campaign.help-missing", EvaluateHelpMissing);
            map.Add("campaign.frequency-missing", EvaluateFrequencyMissing);
            map.Add("campaign.privacy-missing", EvaluatePrivacyMissing);
            map.Add("campaign.url-not-https", EvaluateUrlNotHttps);
            map.Add("campaign.privacy-no-sms-statement", EvaluatePrivacyNoSmsStatement);
            map.Add("campaign.privacy-text-not-supplied", EvaluatePrivacyTextNotSupplied);
            map.Add("campaign.terms-missing", EvaluateTermsMissing);
            map.Add("campaign.charity-needs-ein", EvaluateCharityNeedsEin);
            map.Add("campaign.prohibited-content", EvaluateProhibitedContent);
            map.Add("campaign.age-gated", EvaluateAgeGated);
            return map;
        }

        /// <summary>Builds the strict table reader: camelCase names, no unknown keys, enum names and dates as strings.</summary>
        /// <returns>The options; one instance is shared because they are read-only after first use.</returns>
        private static JsonSerializerOptions CreateTableOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions();
            options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
            return options;
        }

        /// <summary>Reports a draft that flags age-gated content.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateAgeGated(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (!registration.AgeGatedContent)
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration flags age-gated content, which a carrier reviews by hand and may refuse for an A2P campaign.",
                "age-gated content flag: true");
        }

        /// <summary>Reports a charity registration without an EIN.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateCharityNeedsEin(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (registration.UseCase != CampaignUseCase.Charity || !string.IsNullOrWhiteSpace(registration.Ein))
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration declares the Charity use case and supplies no EIN, which a registry asks for to confirm the nonprofit.",
                "use case: Charity, EIN: (none)");
        }

        /// <summary>Reports a description that is too short or that never names the brand.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateDescriptionVague(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            string description = registration.Description == null ? string.Empty : registration.Description.Trim();
            string evidence = description.Length == 0 ? "(no description)" : description;
            if (description.Length < preflight._parameters.MinDescriptionLength)
            {
                Add(
                    report,
                    rule,
                    "The campaign description is shorter than "
                    + preflight._parameters.MinDescriptionLength.ToString(CultureInfo.InvariantCulture)
                    + " characters, which a reviewer treats as vague.",
                    evidence);
                return;
            }
            if (!ContainsBrand(description, registration.BrandLegalName))
            {
                Add(
                    report,
                    rule,
                    "The campaign description never names the brand "
                    + BrandText(registration.BrandLegalName)
                    + ", so a reviewer cannot tie the campaign to the brand.",
                    evidence);
            }
        }

        /// <summary>Reports a draft that does not state the message frequency.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateFrequencyMissing(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (!string.IsNullOrWhiteSpace(registration.MessageFrequency))
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration does not state the message frequency, and carriers reject a campaign without it.",
                "(no message frequency)");
        }

        /// <summary>Reports a help keyword list without HELP, or a help response that is missing or never names the brand.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateHelpMissing(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            bool hasHelp = HasKeyword(registration.HelpKeywords, "HELP");
            bool hasResponse = !string.IsNullOrWhiteSpace(registration.HelpResponse);
            if (hasHelp && hasResponse && ContainsBrand(registration.HelpResponse, registration.BrandLegalName))
            {
                return;
            }
            if (!hasHelp)
            {
                Add(
                    report,
                    rule,
                    "The help keywords do not include HELP, and carriers require HELP for every campaign.",
                    JoinKeywords(registration.HelpKeywords));
                return;
            }
            string response = hasResponse && registration.HelpResponse != null ? registration.HelpResponse.Trim() : "(no help response)";
            if (!hasResponse)
            {
                Add(
                    report,
                    rule,
                    "The registration supplies no help response text, and a carrier asks for the message HELP returns.",
                    response);
                return;
            }
            Add(
                report,
                rule,
                "The help response never names the brand "
                + BrandText(registration.BrandLegalName)
                + ", so a recipient cannot tell who is texting.",
                response);
        }

        /// <summary>Reports a draft that declares links when no sample message has one.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateLinksNotInSamples(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (!registration.MessagesContainLinks)
            {
                return;
            }
            for (int i = 0; i < registration.SampleMessages.Count; i++)
            {
                if (preflight.UrlsIn(registration.SampleMessages[i]).Count > 0)
                {
                    return;
                }
            }
            Add(
                report,
                rule,
                "The registration says its messages contain links, and no sample message has a URL.",
                JoinSamples(registration.SampleMessages));
        }

        /// <summary>Reports a URL in a sample when the draft says its messages contain no links.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateLinksUndeclared(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (registration.MessagesContainLinks)
            {
                return;
            }
            for (int i = 0; i < registration.SampleMessages.Count; i++)
            {
                List<string> urls = preflight.UrlsIn(registration.SampleMessages[i]);
                if (urls.Count == 0)
                {
                    continue;
                }
                Add(
                    report,
                    rule,
                    SampleMessagePrefix
                    + i.ToString(CultureInfo.InvariantCulture)
                    + " contains the URL "
                    + urls[0]
                    + " and the registration says its messages contain no links.",
                    SampleEvidence(i, urls[0]));
            }
        }

        /// <summary>Reports opt-in that is implied or spoken with no written evidence, or no method at all.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateOptInUnproven(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (registration.OptInMethod == OptInMethod.None)
            {
                Add(
                    report,
                    rule,
                    "The registration names no opt-in method, and a carrier needs a stored record that the recipient agreed.",
                    "opt-in method: None");
                return;
            }
            if (registration.OptInMethod != OptInMethod.Verbal && registration.OptInMethod != OptInMethod.Other)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(registration.OptInEvidence))
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration describes opt-in as "
                + registration.OptInMethod
                + " and supplies no written evidence, which a carrier cannot audit.",
                "opt-in method: " + registration.OptInMethod);
        }

        /// <summary>Reports an opt-out keyword list without STOP.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateOptOutKeywords(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (HasKeyword(registration.OptOutKeywords, "STOP"))
            {
                return;
            }
            Add(
                report,
                rule,
                "The opt-out keywords do not include STOP, and carriers require STOP for every campaign.",
                JoinKeywords(registration.OptOutKeywords));
        }

        /// <summary>Reports a draft with no privacy policy URL.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluatePrivacyMissing(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (!string.IsNullOrWhiteSpace(registration.PrivacyPolicyUrl))
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration has no privacy policy URL, and a registry rejects a campaign without one.",
                "(no privacy policy URL)");
        }

        /// <summary>Reports supplied privacy policy text that lacks the SMS data-sharing statement.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluatePrivacyNoSmsStatement(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (string.IsNullOrWhiteSpace(registration.PrivacyPolicyText))
            {
                return;
            }
            string text = registration.PrivacyPolicyText.Trim();
            if (preflight._privacyStatement.CheckedIsMatch(text) || preflight._privacyStatementSwapped.CheckedIsMatch(text))
            {
                return;
            }
            Add(
                report,
                rule,
                "The privacy policy text does not state that mobile information is not shared with third parties for marketing, which a carrier asks for.",
                text);
        }

        /// <summary>Notes that no privacy policy text was supplied, so the SMS statement could not be checked.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluatePrivacyTextNotSupplied(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (!string.IsNullOrWhiteSpace(registration.PrivacyPolicyText))
            {
                return;
            }
            Add(
                report,
                rule,
                "The caller supplied no privacy policy text, so the SMS data-sharing statement was not checked.",
                "(no privacy policy text)");
        }

        /// <summary>Reports a draft that flags prohibited content.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateProhibitedContent(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (!registration.ProhibitedContent)
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration flags prohibited content: sex, hate, alcohol, firearms or tobacco, which carriers do not allow in A2P messages.",
                "prohibited content flag: true");
        }

        /// <summary>Reports a sample message that links through a public URL shortener.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluatePublicShortener(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            for (int i = 0; i < registration.SampleMessages.Count; i++)
            {
                List<string> urls = preflight.UrlsIn(registration.SampleMessages[i]);
                HashSet<string> reported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int j = 0; j < urls.Count; j++)
                {
                    string host = HostOf(urls[j]);
                    if (host.Length == 0 || !preflight.IsShortener(host) || !reported.Add(host))
                    {
                        continue;
                    }
                    Add(
                        report,
                        rule,
                        SampleMessagePrefix
                        + i.ToString(CultureInfo.InvariantCulture)
                        + " links through the public URL shortener "
                        + host
                        + ", which carriers and registries treat as a link they cannot inspect.",
                        SampleEvidence(i, urls[j]));
                }
            }
        }

        /// <summary>Reports each sample message that never names the brand.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateSampleMissingBrand(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            for (int i = 0; i < registration.SampleMessages.Count; i++)
            {
                string? sample = registration.SampleMessages[i];
                if (ContainsBrand(sample, registration.BrandLegalName))
                {
                    continue;
                }
                Add(
                    report,
                    rule,
                    SampleMessagePrefix
                    + i.ToString(CultureInfo.InvariantCulture)
                    + " never names the brand "
                    + BrandText(registration.BrandLegalName)
                    + ".",
                    SampleEvidence(i, sample));
            }
        }

        /// <summary>Reports a draft whose sample messages never show the opt-out wording.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateSampleMissingOptOut(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            for (int i = 0; i < registration.SampleMessages.Count; i++)
            {
                string? sample = registration.SampleMessages[i];
                if (sample != null && preflight._optOutPattern.CheckedIsMatch(sample))
                {
                    return;
                }
            }
            Add(
                report,
                rule,
                "No sample message tells the recipient how to opt out, and carriers require opt-out wording in every sample.",
                JoinSamples(registration.SampleMessages));
        }

        /// <summary>Reports fewer sample messages than the table's minimum.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateSamplesTooFew(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            int count = registration.SampleMessages.Count;
            if (count >= preflight._parameters.MinSamples)
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration supplies "
                + count.ToString(CultureInfo.InvariantCulture)
                + " sample messages and a registry asks for at least "
                + preflight._parameters.MinSamples.ToString(CultureInfo.InvariantCulture)
                + ".",
                "sample messages: " + count.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Reports more sample messages than the table's maximum.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateSamplesTooMany(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            int count = registration.SampleMessages.Count;
            if (count <= preflight._parameters.MaxSamples)
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration supplies "
                + count.ToString(CultureInfo.InvariantCulture)
                + " sample messages and a registry asks for no more than "
                + preflight._parameters.MaxSamples.ToString(CultureInfo.InvariantCulture)
                + ".",
                "sample messages: " + count.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Reports a marketing phrase in a sample of a use case that is not a marketing use case.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateSampleUseCaseMismatch(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            CampaignUseCase useCase = registration.UseCase;
            if (useCase == CampaignUseCase.Marketing || useCase == CampaignUseCase.Mixed || useCase == CampaignUseCase.LowVolumeMixed)
            {
                return;
            }

            for (int i = 0; i < registration.SampleMessages.Count; i++)
            {
                string? sample = registration.SampleMessages[i];
                string? keyword = preflight.MarketingKeywordIn(sample);
                if (keyword == null)
                {
                    continue;
                }
                Add(
                    report,
                    rule,
                    SampleMessagePrefix
                    + i.ToString(CultureInfo.InvariantCulture)
                    + " contains the marketing phrase \""
                    + keyword
                    + "\" and the registration declares the "
                    + useCase
                    + " use case.",
                    SampleEvidence(i, sample));
            }
        }

        /// <summary>Reports a draft with no terms URL.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateTermsMissing(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (!string.IsNullOrWhiteSpace(registration.TermsUrl))
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration has no terms of service URL, which a registry asks for next to the privacy policy.",
                "(no terms URL)");
        }

        /// <summary>Reports the policy, terms and opt-in URLs that do not use https.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateUrlNotHttps(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            CheckPolicyUrl(report, rule, registration.PrivacyPolicyUrl, "privacy policy");
            CheckPolicyUrl(report, rule, registration.TermsUrl, "terms");

            List<string> evidenceUrls = preflight.UrlsIn(registration.OptInEvidence);
            for (int i = 0; i < evidenceUrls.Count; i++)
            {
                if (!IsHttp(evidenceUrls[i]))
                {
                    continue;
                }
                Add(
                    report,
                    rule,
                    "The opt-in evidence links to " + evidenceUrls[i] + ", which does not use https.",
                    evidenceUrls[i]);
            }
        }

        /// <summary>Reports a draft that names no use case.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void EvaluateUseCaseMissing(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report)
        {
            if (registration.UseCase != CampaignUseCase.None)
            {
                return;
            }
            Add(
                report,
                rule,
                "The registration declares no campaign use case, and The Campaign Registry rejects a campaign that does not name one.",
                "use case: None");
        }

        /// <summary>Tells whether a keyword list holds one exact keyword, ignoring case.</summary>
        /// <param name="keywords">The keywords.</param>
        /// <param name="keyword">The keyword to look for, for example <c>STOP</c>.</param>
        /// <returns>True when one entry equals the keyword.</returns>
        private static bool HasKeyword(IReadOnlyList<string> keywords, string keyword)
        {
            for (int i = 0; i < keywords.Count; i++)
            {
                string entry = keywords[i] == null ? string.Empty : keywords[i].Trim();
                if (string.Equals(entry, keyword, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Takes the host of a URL or a bare host with a path, lower-cased.</summary>
        /// <param name="url">The URL.</param>
        /// <returns>The host without user information or port, or an empty string when it names none.</returns>
        private static string HostOf(string url)
        {
            string rest = url;
            int scheme = rest.IndexOf("://", StringComparison.Ordinal);
            if (scheme >= 0)
            {
                rest = rest.Substring(scheme + 3);
            }
            int cut = rest.IndexOfAny(new char[] { '/', '?', '#' });
            if (cut >= 0)
            {
                rest = rest.Substring(0, cut);
            }
            int at = rest.LastIndexOf('@');
            if (at >= 0)
            {
                rest = rest.Substring(at + 1);
            }
            int colon = rest.IndexOf(':');
            if (colon >= 0)
            {
                rest = rest.Substring(0, colon);
            }
            return rest.ToLowerInvariant();
        }

        /// <summary>Tells whether a text names a plaintext HTTP endpoint.</summary>
        /// <param name="url">The URL.</param>
        /// <returns>True when the trimmed URL parses and its scheme is <see cref="Uri.UriSchemeHttp"/>, ignoring case.</returns>
        private static bool IsHttp(string url)
        {
            Uri? parsed;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out parsed))
            {
                return false;
            }
            return string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Tells whether a text starts with the https scheme.</summary>
        /// <param name="url">The URL.</param>
        /// <returns>True when the trimmed URL starts with <c>https://</c>, ignoring case.</returns>
        private static bool IsHttps(string url)
        {
            return url.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Tells whether a host is a public URL shortener the table names.</summary>
        /// <param name="host">The lower-cased host.</param>
        /// <returns>True when the host equals a configured shortener host, ignoring case.</returns>
        private bool IsShortener(string host)
        {
            for (int i = 0; i < _parameters.ShortenerHosts.Count; i++)
            {
                if (string.Equals(host, _parameters.ShortenerHosts[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Names a keyword list, or a note when it is empty.</summary>
        /// <param name="keywords">The keywords.</param>
        /// <returns>The keywords joined by <c>, </c>, or a note when there are none.</returns>
        private static string JoinKeywords(IReadOnlyList<string> keywords)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < keywords.Count; i++)
            {
                string keyword = keywords[i] == null ? string.Empty : keywords[i].Trim();
                if (keyword.Length > 0)
                {
                    parts.Add(keyword);
                }
            }
            if (parts.Count == 0)
            {
                return "(no keywords)";
            }
            return string.Join(", ", parts);
        }

        /// <summary>Names every sample message with its index for a rule about the set as a whole.</summary>
        /// <param name="samples">The sample messages.</param>
        /// <returns>The samples joined by <c> | </c>, or a note when there are none.</returns>
        private static string JoinSamples(IReadOnlyList<string> samples)
        {
            if (samples.Count == 0)
            {
                return "(no sample messages)";
            }
            List<string> parts = new List<string>();
            for (int i = 0; i < samples.Count; i++)
            {
                parts.Add(SampleEvidence(i, samples[i]));
            }
            return string.Join(" | ", parts);
        }

        /// <summary>Takes the first marketing keyword a text contains, ignoring case.</summary>
        /// <param name="text">The text, or null.</param>
        /// <returns>The keyword, or null when the text holds none.</returns>
        private string? MarketingKeywordIn(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            for (int i = 0; i < _parameters.MarketingKeywords.Count; i++)
            {
                string keyword = _parameters.MarketingKeywords[i];
                if (text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return keyword;
                }
            }
            return null;
        }

        /// <summary>Parses a table severity: <c>error</c>, <c>warning</c> or <c>info</c>.</summary>
        /// <param name="value">The severity text.</param>
        /// <param name="code">The rule code, for the error message.</param>
        /// <returns>The severity.</returns>
        /// <exception cref="InvalidDataException">The value names no severity.</exception>
        private static DeliverabilitySeverity ParseSeverity(string? value, string code)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                string lower = value.Trim().ToLowerInvariant();
                if (string.Equals(lower, "error", StringComparison.Ordinal))
                {
                    return DeliverabilitySeverity.Error;
                }
                if (string.Equals(lower, "warning", StringComparison.Ordinal))
                {
                    return DeliverabilitySeverity.Warning;
                }
                if (string.Equals(lower, "info", StringComparison.Ordinal))
                {
                    return DeliverabilitySeverity.Info;
                }
            }
            throw new InvalidDataException(TenDlcRulePrefix + code + " must name the severity error, warning or info.");
        }

        private static IReadOnlyList<string> ReadEntries(List<string?> entries, string error)
        {
            List<string> values = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                string? entry = entries[i];
                string value = entry == null ? string.Empty : entry.Trim();
                if (value.Length > 0)
                {
                    values.Add(value);
                }
            }
            if (values.Count == 0)
            {
                throw new InvalidDataException(error);
            }
            return values.AsReadOnly();
        }

        private static (int Description, int Minimum, int Maximum) ReadLimits(ParametersFile parameters)
        {
            if (!parameters.MinDescriptionLength.HasValue || parameters.MinDescriptionLength.Value < 1)
            {
                throw new InvalidDataException("The 10DLC rules table needs minDescriptionLength of 1 or more.");
            }
            if (!parameters.MinSamples.HasValue || parameters.MinSamples.Value < 1)
            {
                throw new InvalidDataException("The 10DLC rules table needs minSamples of 1 or more.");
            }
            if (!parameters.MaxSamples.HasValue || parameters.MaxSamples.Value < parameters.MinSamples.Value)
            {
                throw new InvalidDataException("The 10DLC rules table needs maxSamples of at least minSamples.");
            }
            return (parameters.MinDescriptionLength.Value, parameters.MinSamples.Value, parameters.MaxSamples.Value);
        }

        private static TenDlcParameters ReadParameters(ParametersFile parameters)
        {
            (int description, int minimum, int maximum) = ReadLimits(parameters);
            if (parameters.ShortenerHosts == null || parameters.ShortenerHosts.Count == 0)
            {
                throw new InvalidDataException("The 10DLC rules table needs at least one shortener host.");
            }
            if (parameters.MarketingKeywords == null || parameters.MarketingKeywords.Count == 0)
            {
                throw new InvalidDataException("The 10DLC rules table needs at least one marketing keyword.");
            }
            if (string.IsNullOrWhiteSpace(parameters.OptOutPattern))
            {
                throw new InvalidDataException("The 10DLC rules table needs an optOutPattern.");
            }

            return new TenDlcParameters(
                description,
                minimum,
                maximum,
                ReadEntries(parameters.ShortenerHosts, "Every shortener host in the 10DLC rules table is blank."),
                ReadEntries(parameters.MarketingKeywords, "Every marketing keyword in the 10DLC rules table is blank."),
                parameters.OptOutPattern.Trim());
        }

        private static TenDlcRule ReadRule(RuleFile? file, HashSet<string> seen)
        {
            if (file == null || string.IsNullOrWhiteSpace(file.Code))
            {
                throw new InvalidDataException("A 10DLC rule in the table has no code.");
            }

            string code = file.Code.Trim();
            if (!seen.Add(code))
            {
                throw new InvalidDataException("The 10DLC rules table lists " + code + " twice.");
            }
            if (!Evaluators.ContainsKey(code))
            {
                throw new InvalidDataException("The 10DLC rules table names " + code + ", which has no check in this package.");
            }
            if (!file.Enabled.HasValue)
            {
                throw new InvalidDataException(TenDlcRulePrefix + code + " must say whether it is enabled.");
            }
            if (string.IsNullOrWhiteSpace(file.Source))
            {
                throw new InvalidDataException(TenDlcRulePrefix + code + " must name its source.");
            }

            DateTime verified;
            string lastVerified = file.LastVerified == null ? string.Empty : file.LastVerified.Trim();
            if (!DateTime.TryParseExact(lastVerified, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out verified))
            {
                throw new InvalidDataException(TenDlcRulePrefix + code + " must carry lastVerified as yyyy-MM-dd.");
            }

            return new TenDlcRule(code, ParseSeverity(file.Severity, code), file.Enabled.Value, file.Source.Trim(), lastVerified);
        }

        private static IReadOnlyList<TenDlcRule> ReadRules(List<RuleFile?> files)
        {
            List<TenDlcRule> rules = new List<TenDlcRule>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < files.Count; i++)
            {
                rules.Add(ReadRule(files[i], seen));
            }

            return rules.AsReadOnly();
        }

        /// <summary>Names one sample message with its index, so a per-sample finding points at the draft line.</summary>
        /// <param name="index">The zero-based sample index.</param>
        /// <param name="sample">The sample text, or null.</param>
        /// <returns><c>sample[&lt;i&gt;]: &lt;text&gt;</c>.</returns>
        private static string SampleEvidence(int index, string? sample)
        {
            string text = sample == null ? string.Empty : sample.Trim();
            if (text.Length == 0)
            {
                text = "(empty sample)";
            }
            return "sample[" + index.ToString(CultureInfo.InvariantCulture) + "]: " + text;
        }

        /// <summary>
        /// Collects the URLs of a text: every <c>http</c> or <c>https</c> URL, then every bare host with a path. A bare
        /// host inside a scheme URL is part of that URL and is not collected twice.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <returns>The URLs in text order, without duplicate text.</returns>
        private List<string> UrlsIn(string? text)
        {
            List<string> urls = new List<string>();
            if (string.IsNullOrEmpty(text))
            {
                return urls;
            }

            foreach (Match match in _schemeUrl.ReadMatches(text))
            {
                AddUrl(urls, match.Value);
            }
            string rest = RegexExecution.Run(() => _schemeUrl.Replace(text, " "));
            foreach (Match match in _bareHost.ReadMatches(rest))
            {
                AddUrl(urls, match.Value);
            }
            return urls;
        }

        /// <summary>The parameters as JSON holds them.</summary>
        private sealed class ParametersFile
        {
            /// <summary>The phrases that mark a marketing message.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public List<string?>? MarketingKeywords { get; set; }

            /// <summary>The most accepted sample messages before a warning.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public int? MaxSamples { get; set; }

            /// <summary>The shortest accepted description.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public int? MinDescriptionLength { get; set; }

            /// <summary>The fewest accepted sample messages.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public int? MinSamples { get; set; }

            /// <summary>The regular expression that opt-out wording matches.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(5)]
            public string? OptOutPattern { get; set; }

            /// <summary>The public URL shortener hosts.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public List<string?>? ShortenerHosts { get; set; }
        }

        /// <summary>One check: it adds zero or more findings for one rule.</summary>
        /// <param name="preflight">The loaded table.</param>
        /// <param name="rule">The rule that fired.</param>
        /// <param name="registration">The draft.</param>
        /// <param name="report">The report the findings go into.</param>
        private delegate void RuleCheck(TenDlcPreflight preflight, TenDlcRule rule, CampaignRegistration registration, DeliverabilityReport report);

        /// <summary>One rule as JSON holds it.</summary>
        private sealed class RuleFile
        {
            /// <summary>The stable dotted finding code.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string? Code { get; set; }

            /// <summary>True when the check runs.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public bool? Enabled { get; set; }

            /// <summary>The date a maintainer last checked the rule, as <c>yyyy-MM-dd</c>.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public string? LastVerified { get; set; }

            /// <summary><c>error</c>, <c>warning</c> or <c>info</c>.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string? Severity { get; set; }

            /// <summary>The document that explains the rule.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public string? Source { get; set; }
        }

        /// <summary>The table as JSON holds it: the parameters and the rules.</summary>
        private sealed class TableFile
        {
            [System.Text.Json.Serialization.JsonConstructor]
            public TableFile(ParametersFile? parameters, List<RuleFile?>? rules)
            {
                Parameters = parameters;
                Rules = rules;
            }

            /// <summary>The parameters every check reads.</summary>
            public ParametersFile? Parameters { get; }

            /// <summary>The rules.</summary>
            public List<RuleFile?>? Rules { get; }
        }

        /// <summary>The table parameters every check reads, validated and read-only.</summary>
        private sealed class TenDlcParameters
        {
            /// <summary>Creates the parameters. The constructor of the preflight has already validated them.</summary>
            /// <param name="minDescriptionLength">The shortest accepted description.</param>
            /// <param name="minSamples">The fewest accepted sample messages.</param>
            /// <param name="maxSamples">The most accepted sample messages before a warning.</param>
            /// <param name="shortenerHosts">The public URL shortener hosts.</param>
            /// <param name="marketingKeywords">The phrases that mark a marketing message.</param>
            /// <param name="optOutPattern">The regular expression that opt-out wording matches.</param>
            public TenDlcParameters(
                int minDescriptionLength,
                int minSamples,
                int maxSamples,
                IReadOnlyList<string> shortenerHosts,
                IReadOnlyList<string> marketingKeywords,
                string optOutPattern)
            {
                MinDescriptionLength = minDescriptionLength;
                MinSamples = minSamples;
                MaxSamples = maxSamples;
                ShortenerHosts = shortenerHosts;
                MarketingKeywords = marketingKeywords;
                OptOutPattern = optOutPattern;
            }

            /// <summary>The phrases that mark a marketing message.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public IReadOnlyList<string> MarketingKeywords { get; }

            /// <summary>The most accepted sample messages before a warning.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public int MaxSamples { get; }

            /// <summary>The shortest accepted description, in characters.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public int MinDescriptionLength { get; }

            /// <summary>The fewest accepted sample messages.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public int MinSamples { get; }

            /// <summary>The regular expression that opt-out wording matches.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(5)]
            public string OptOutPattern { get; }

            /// <summary>The public URL shortener hosts.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public IReadOnlyList<string> ShortenerHosts { get; }
        }

        /// <summary>One enabled or disabled rule from the table.</summary>
        private sealed class TenDlcRule
        {
            /// <summary>Creates a rule.</summary>
            /// <param name="code">The stable dotted finding code.</param>
            /// <param name="severity">The severity the finding carries.</param>
            /// <param name="enabled">True when the check runs.</param>
            /// <param name="source">The document that explains the rule, used as the finding's DocUrl.</param>
            /// <param name="lastVerified">The date a maintainer last checked the rule at its source.</param>
            public TenDlcRule(string code, DeliverabilitySeverity severity, bool enabled, string source, string lastVerified)
            {
                Code = code;
                Severity = severity;
                Enabled = enabled;
                Source = source;
                LastVerified = lastVerified;
            }

            /// <summary>The stable dotted finding code.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Code { get; }

            /// <summary>True when the check runs.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public bool Enabled { get; }

            /// <summary>The date a maintainer last checked the rule at its source.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public string LastVerified { get; }

            /// <summary>The severity the finding carries.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public DeliverabilitySeverity Severity { get; }

            /// <summary>The document that explains the rule.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public string Source { get; }
        }
    }
}
