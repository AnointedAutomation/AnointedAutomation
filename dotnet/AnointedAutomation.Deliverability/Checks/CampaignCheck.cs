// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// One 10DLC campaign registration: the brand, use case, description, sample messages, opt-in, privacy policy,
    /// data-sharing statement and message frequency the carriers review.
    /// </summary>
    public sealed class CampaignRegistration
    {
        private readonly IReadOnlyList<string> _sampleMessages;

        /// <summary>Creates a campaign registration.</summary>
        /// <param name="brand">The brand the messages come from.</param>
        /// <param name="useCase">The use case, for example <c>Marketing</c>.</param>
        /// <param name="description">What the campaign sends, in 40 characters or more.</param>
        /// <param name="sampleMessages">At least two sample messages, each with an opt-out and a HELP instruction.</param>
        /// <param name="optInDescription">How a recipient agrees to receive the messages.</param>
        /// <param name="privacyPolicyUrl">The privacy policy URL, on https, or null when there is none yet.</param>
        /// <param name="frequency">How often the messages arrive, or null when it is not stated.</param>
        /// <param name="dataSharingStatement">The SMS data-sharing statement, or null when it is missing.</param>
        /// <exception cref="ArgumentNullException">A required string or the samples list is null.</exception>
        public CampaignRegistration(
            string brand,
            string useCase,
            string description,
            IReadOnlyList<string> sampleMessages,
            string optInDescription,
            string? privacyPolicyUrl,
            string? frequency,
            string? dataSharingStatement)
        {
            if (brand == null)
            {
                throw new ArgumentNullException(nameof(brand));
            }
            if (useCase == null)
            {
                throw new ArgumentNullException(nameof(useCase));
            }
            if (description == null)
            {
                throw new ArgumentNullException(nameof(description));
            }
            if (sampleMessages == null)
            {
                throw new ArgumentNullException(nameof(sampleMessages));
            }
            if (optInDescription == null)
            {
                throw new ArgumentNullException(nameof(optInDescription));
            }

            Brand = brand;
            UseCase = useCase;
            Description = description;
            _sampleMessages = new List<string>(sampleMessages).AsReadOnly();
            OptInDescription = optInDescription;
            PrivacyPolicyUrl = privacyPolicyUrl;
            Frequency = frequency;
            DataSharingStatement = dataSharingStatement;
        }

        /// <summary>The brand the messages come from.</summary>
        public string Brand { get; }

        /// <summary>The use case.</summary>
        public string UseCase { get; }

        /// <summary>What the campaign sends.</summary>
        public string Description { get; }

        /// <summary>The sample messages.</summary>
        public IReadOnlyList<string> SampleMessages { get { return _sampleMessages; } }

        /// <summary>How a recipient agrees to receive the messages.</summary>
        public string OptInDescription { get; }

        /// <summary>The privacy policy URL, or null when there is none yet.</summary>
        public string? PrivacyPolicyUrl { get; }

        /// <summary>How often the messages arrive, or null when it is not stated.</summary>
        public string? Frequency { get; }

        /// <summary>The SMS data-sharing statement, or null when it is missing.</summary>
        public string? DataSharingStatement { get; }
    }

    /// <summary>One accepted use case and the description words that show it.</summary>
    public sealed class CampaignUseCase
    {
        /// <summary>The use case name, for example <c>Marketing</c>.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Words a description of this use case contains.</summary>
        public string[] DescriptionKeywords { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// The carrier rules a campaign is checked against, read from the embedded <c>rules/campaign-rules.json</c>. The npm
    /// package reads the same table, and a cross-stack test asserts the two files are identical, so a threshold changes
    /// as data in both stacks.
    /// </summary>
    public sealed class CampaignRules
    {
        private static readonly Lazy<CampaignRules> DefaultRules = new Lazy<CampaignRules>(LoadDefault);

        /// <summary>The shortest description the default rules accept.</summary>
        public int MinimumDescriptionLength { get; set; }

        /// <summary>The number of sample messages the default rules ask for.</summary>
        public int MinimumSampleMessages { get; set; }

        /// <summary>The shortest useful opt-in description.</summary>
        public int MinimumOptInLength { get; set; }

        /// <summary>The most messages per month one campaign may state.</summary>
        public int MaximumMessagesPerMonth { get; set; }

        /// <summary>Words that say nothing about what a message contains.</summary>
        public string[] VagueTerms { get; set; } = Array.Empty<string>();

        /// <summary>Public link shorteners the carriers do not accept.</summary>
        public string[] PublicShorteners { get; set; } = Array.Empty<string>();

        /// <summary>Words that show a verbal or implied opt-in.</summary>
        public string[] VerbalOptInPhrases { get; set; } = Array.Empty<string>();

        /// <summary>Words that tell a recipient how to stop the messages.</summary>
        public string[] OptOutKeywords { get; set; } = Array.Empty<string>();

        /// <summary>Words that tell a recipient how to get help.</summary>
        public string[] HelpKeywords { get; set; } = Array.Empty<string>();

        /// <summary>Phrases that state how often the messages arrive.</summary>
        public string[] FrequencyWords { get; set; } = Array.Empty<string>();

        /// <summary>Phrases of the SMS data-sharing statement.</summary>
        public string[] DataSharingPhrases { get; set; } = Array.Empty<string>();

        /// <summary>The accepted use cases.</summary>
        public CampaignUseCase[] UseCases { get; set; } = Array.Empty<CampaignUseCase>();

        /// <summary>The rules table this package ships.</summary>
        public static CampaignRules Default { get { return DefaultRules.Value; } }

        /// <summary>Reads a rules table from JSON, so a caller or a test can swap in its own.</summary>
        /// <param name="json">The rules table as JSON.</param>
        /// <returns>The parsed table.</returns>
        /// <exception cref="ArgumentException">The JSON is not a rules table.</exception>
        public static CampaignRules Load(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("A rules table in JSON is required.", nameof(json));
            }

            try
            {
                CampaignRules? rules = JsonSerializer.Deserialize<CampaignRules>(json, Options);
                if (rules == null)
                {
                    throw new ArgumentException("The rules table is empty.", nameof(json));
                }
                return rules;
            }
            catch (JsonException error)
            {
                Trace.TraceWarning("The campaign rules table could not be read: " + error.Message);
                throw new ArgumentException("The rules table is not valid JSON: " + error.Message, nameof(json), error);
            }
        }

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        };

        private static CampaignRules LoadDefault()
        {
            const string name = "AnointedAutomation.Deliverability.rules.campaign-rules.json";
            using Stream? stream = typeof(CampaignRules).Assembly.GetManifestResourceStream(name);
            if (stream == null)
            {
                throw new InvalidOperationException("The embedded rules table " + name + " is missing.");
            }
            using StreamReader reader = new StreamReader(stream);
            return Load(reader.ReadToEnd());
        }
    }

    /// <summary>
    /// Checks a 10DLC campaign registration before it is submitted: the brand, use case, description, sample messages,
    /// opt-in, privacy policy, data-sharing statement and message frequency.
    /// </summary>
    public static class CampaignCheck
    {
        /// <summary>Checks one campaign registration against the default rules.</summary>
        /// <param name="registration">The campaign to check.</param>
        /// <returns>The findings. A ready campaign reports <c>campaign.valid</c> with the info severity.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="registration"/> is null.</exception>
        public static DeliverabilityReport Check(CampaignRegistration registration)
        {
            return Check(registration, CampaignRules.Default);
        }

        /// <summary>Checks one campaign registration against a rules table.</summary>
        /// <param name="registration">The campaign to check.</param>
        /// <param name="rules">The rules table, so a test or a caller can supply its own.</param>
        /// <returns>The findings. A ready campaign reports <c>campaign.valid</c> with the info severity.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="registration"/> or <paramref name="rules"/> is null.</exception>
        public static DeliverabilityReport Check(CampaignRegistration registration, CampaignRules rules)
        {
            if (registration == null)
            {
                throw new ArgumentNullException(nameof(registration));
            }
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            DeliverabilityReport report = new DeliverabilityReport();
            string description = registration.Description.Trim();
            string brand = registration.Brand.Trim();
            string useCase = registration.UseCase.Trim();

            if (description.Length == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.description.missing",
                    DeliverabilitySeverity.Error,
                    "The campaign needs a description.",
                    "description",
                    Docs.TenDlc));
            }
            else
            {
                if (description.Length < rules.MinimumDescriptionLength)
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.description.too-short",
                        DeliverabilitySeverity.Error,
                        "The campaign description is shorter than the minimum the carriers accept.",
                        description.Length.ToString(CultureInfo.InvariantCulture) + " characters",
                        Docs.TenDlc));
                }
                if (IsVague(description, rules.VagueTerms))
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.description.vague",
                        DeliverabilitySeverity.Warning,
                        "The campaign description is too vague to review; name what the messages contain.",
                        description,
                        Docs.TenDlc));
                }
            }

            foreach (string shortener in ShortenerMatches(description, rules.PublicShorteners))
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.shortener.public",
                    DeliverabilitySeverity.Warning,
                    "A public link shortener hides the destination from the carriers.",
                    shortener,
                    Docs.TenDlc));
            }

            if (brand.Length == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.brand.missing",
                    DeliverabilitySeverity.Error,
                    "The campaign needs a brand.",
                    "brand",
                    Docs.TenDlc));
            }

            CampaignUseCase? selected = FindUseCase(rules, useCase);
            if (selected == null)
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.use-case.invalid",
                    DeliverabilitySeverity.Error,
                    "The use case is not one The Campaign Registry accepts.",
                    useCase,
                    Docs.TenDlc));
            }
            else if (description.Length != 0 && !MentionsAny(description, selected.DescriptionKeywords))
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.use-case.mismatch",
                    DeliverabilitySeverity.Warning,
                    "The description does not match the use case, so the carriers may reject the registration.",
                    useCase,
                    Docs.TenDlc));
            }

            if (registration.SampleMessages.Count < rules.MinimumSampleMessages)
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.samples.missing",
                    DeliverabilitySeverity.Error,
                    "The campaign needs at least two sample messages.",
                    registration.SampleMessages.Count.ToString(CultureInfo.InvariantCulture) + " messages",
                    Docs.TenDlc));
            }
            for (int i = 0; i < registration.SampleMessages.Count; i++)
            {
                string sample = registration.SampleMessages[i];
                if (!ContainsAny(sample, rules.OptOutKeywords))
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.sample.opt-out",
                        DeliverabilitySeverity.Error,
                        "A sample message has no opt-out instruction.",
                        sample,
                        Docs.TenDlc));
                }
                if (!ContainsAny(sample, rules.HelpKeywords))
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.sample.help",
                        DeliverabilitySeverity.Warning,
                        "A sample message has no HELP instruction.",
                        sample,
                        Docs.TenDlc));
                }
                if (brand.Length != 0 && !ContainsAny(sample, new string[] { brand }))
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.brand.sample",
                        DeliverabilitySeverity.Warning,
                        "A sample message does not name the brand.",
                        sample,
                        Docs.TenDlc));
                }
                foreach (string shortener in ShortenerMatches(sample, rules.PublicShorteners))
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.shortener.public",
                        DeliverabilitySeverity.Warning,
                        "A public link shortener hides the destination from the carriers.",
                        shortener,
                        Docs.TenDlc));
                }
            }

            string optIn = registration.OptInDescription.Trim();
            if (optIn.Length == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.opt-in.missing",
                    DeliverabilitySeverity.Error,
                    "The campaign needs an opt-in description.",
                    "optInDescription",
                    Docs.TenDlc));
            }
            else
            {
                if (optIn.Length < rules.MinimumOptInLength)
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.opt-in.too-short",
                        DeliverabilitySeverity.Warning,
                        "The campaign opt-in description is shorter than the minimum.",
                        optIn.Length.ToString(CultureInfo.InvariantCulture) + " characters",
                        Docs.TenDlc));
                }
                string? verbal = FirstMatch(optIn, rules.VerbalOptInPhrases);
                if (verbal != null)
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.opt-in.verbal",
                        DeliverabilitySeverity.Error,
                        "The opt-in is verbal or implied; the carriers require a recorded, express consent.",
                        verbal,
                        Docs.TenDlc));
                }
            }

            string? privacy = registration.PrivacyPolicyUrl;
            string privacyText = privacy == null ? string.Empty : privacy.Trim();
            if (privacyText.Length == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.privacy.missing",
                    DeliverabilitySeverity.Error,
                    "The campaign needs a privacy policy URL.",
                    "privacyPolicyUrl",
                    Docs.TenDlc));
            }
            else if (!privacyText.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.privacy.insecure",
                    DeliverabilitySeverity.Error,
                    "The privacy policy URL must use https.",
                    privacyText,
                    Docs.TenDlc));
            }

            string? statementValue = registration.DataSharingStatement;
            string statement = statementValue == null ? string.Empty : statementValue.Trim();
            if (statement.Length == 0 || !ContainsAny(statement, rules.DataSharingPhrases))
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.data-sharing.missing",
                    DeliverabilitySeverity.Warning,
                    "The registration needs the SMS data-sharing statement for the privacy policy.",
                    statement.Length == 0 ? "dataSharingStatement" : statement,
                    Docs.TenDlc));
            }

            string? frequencyValue = registration.Frequency;
            string frequency = frequencyValue == null ? string.Empty : frequencyValue.Trim();
            if (frequency.Length == 0 || !ContainsAny(frequency, rules.FrequencyWords))
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.frequency.missing",
                    DeliverabilitySeverity.Warning,
                    "The registration must state how often the messages arrive.",
                    frequency.Length == 0 ? "frequency" : frequency,
                    Docs.TenDlc));
            }
            else
            {
                int? perMonth = MessagesPerMonth(frequency);
                if (perMonth != null && perMonth > rules.MaximumMessagesPerMonth)
                {
                    report.Add(new DeliverabilityFinding(
                        "campaign.frequency.excessive",
                        DeliverabilitySeverity.Warning,
                        "The stated frequency is more than the carriers expect for one campaign.",
                        frequency,
                        Docs.TenDlc));
                }
            }

            if (report.ErrorCount == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "campaign.valid",
                    DeliverabilitySeverity.Info,
                    "The campaign registration looks ready.",
                    description,
                    Docs.TenDlc));
            }

            return report;
        }

        /// <summary>True when the description has fewer than three words outside the vague terms.</summary>
        /// <param name="description">The description.</param>
        /// <param name="vagueTerms">The words that say nothing specific.</param>
        /// <returns>True for a vague description.</returns>
        private static bool IsVague(string description, string[] vagueTerms)
        {
            string[] words = Regex.Split(description.ToLowerInvariant(), "[^a-z0-9]+");
            int specific = 0;
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Length < 4 || Array.Exists(vagueTerms, term => string.Equals(term, words[i], StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }
                specific++;
            }
            return specific < 3;
        }

        /// <summary>The public shortener hosts in a text, in the order they appear.</summary>
        /// <param name="text">The text.</param>
        /// <param name="shorteners">The shortener hosts.</param>
        /// <returns>The matched hosts.</returns>
        private static List<string> ShortenerMatches(string text, string[] shorteners)
        {
            List<string> matches = new List<string>();
            if (shorteners.Length == 0 || text.Length == 0)
            {
                return matches;
            }

            string pattern = "(?<![a-z0-9.-])(" + string.Join("|", Array.ConvertAll(shorteners, Regex.Escape)) + ")(?![a-z0-9.-])";
            foreach (Match match in Regex.Matches(text, pattern, RegexOptions.IgnoreCase))
            {
                matches.Add(match.Value);
            }
            return matches;
        }

        /// <summary>The first phrase the text contains, or null.</summary>
        /// <param name="text">The text.</param>
        /// <param name="phrases">The phrases.</param>
        /// <returns>The matched phrase, or null.</returns>
        private static string? FirstMatch(string text, string[] phrases)
        {
            for (int i = 0; i < phrases.Length; i++)
            {
                if (text.IndexOf(phrases[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return phrases[i];
                }
            }
            return null;
        }

        /// <summary>True when the text contains any phrase.</summary>
        /// <param name="text">The text.</param>
        /// <param name="phrases">The phrases.</param>
        /// <returns>True for a match.</returns>
        private static bool ContainsAny(string text, string[] phrases)
        {
            return FirstMatch(text, phrases) != null;
        }

        /// <summary>True when the text contains any word, in any case.</summary>
        /// <param name="text">The text.</param>
        /// <param name="words">The words.</param>
        /// <returns>True for a match.</returns>
        private static bool MentionsAny(string text, string[] words)
        {
            return FirstMatch(text, words) != null;
        }

        /// <summary>The use case with this name, or null when the table has none.</summary>
        /// <param name="rules">The rules table.</param>
        /// <param name="useCase">The use case name.</param>
        /// <returns>The use case, or null.</returns>
        private static CampaignUseCase? FindUseCase(CampaignRules rules, string useCase)
        {
            for (int i = 0; i < rules.UseCases.Length; i++)
            {
                if (string.Equals(rules.UseCases[i].Name, useCase, StringComparison.OrdinalIgnoreCase))
                {
                    return rules.UseCases[i];
                }
            }
            return null;
        }

        /// <summary>The messages per month a frequency states, or null when it states no number.</summary>
        /// <param name="frequency">The frequency text.</param>
        /// <returns>The number, or null.</returns>
        private static int? MessagesPerMonth(string frequency)
        {
            Match match = Regex.Match(frequency, @"(\d+)\s*(?:messages?|msgs?|texts?)?\s*(?:per|/)\s*month", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return null;
            }
            int value;
            if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out value))
            {
                return null;
            }
            return value;
        }
    }
}
