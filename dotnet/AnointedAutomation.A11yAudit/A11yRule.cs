// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One accessibility rule and the WCAG 2.2 success criteria it tests, so a finding identifies the rule, the
    /// criterion and the plain-language help that explains the fix. The registry (<see cref="RuleRegistry"/>) holds the
    /// rules; a rule issue adds one there and nothing else changes.
    /// </summary>
    public sealed class A11yRule
    {
        /// <summary>The W3C Understanding page every help URL must sit under.</summary>
        internal const string HelpUrlPrefix = UrlScheme + UrlSeparator + W3CHost + W3CCatalog;

        /// <summary>The https scheme, without its authority delimiter.</summary>
        private const string UrlScheme = "https";

        /// <summary>The delimiter between a URL scheme and its authority.</summary>
        private const string UrlSeparator = "://";

        /// <summary>The W3C catalog path, including its leading separator.</summary>
        private const string W3CCatalog = "/WAI/WCAG22/Understanding/";

        /// <summary>The W3C host that serves the Understanding pages.</summary>
        private const string W3CHost = "www.w3.org";

        /// <summary>The one criterion format a rule may name: major.minor.sub, for example <c>1.1.1</c>.</summary>
        private static readonly Regex CriterionPattern = new Regex(
            "^\\d\\.\\d{1,2}\\.\\d{1,2}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(10));

        private readonly List<string> _criteria;

        /// <summary>Creates a rule.</summary>
        /// <param name="id">
        /// Stable kebab-case id, for example <c>img-alt</c>. Not null or blank; the id is the key a report and a CI gate
        /// use, so it never changes.
        /// </param>
        /// <param name="criteria">
        /// The WCAG 2.2 success criteria the rule tests, for example <c>1.1.1</c>. Not null or empty, and every entry
        /// must be <c>major.minor.sub</c>.
        /// </param>
        /// <param name="level">The conformance level. <see cref="A11yLevel.None"/> is rejected.</param>
        /// <param name="impact">How much a failure blocks a person. <see cref="A11yImpact.None"/> is rejected.</param>
        /// <param name="help">Plain-language explanation and fix, for example <c>Give the image a short alt text.</c> Not null or blank.</param>
        /// <param name="helpUrl">
        /// The W3C Understanding page for the criterion. Must start with
        /// <c>https://www.w3.org/WAI/WCAG22/Understanding/</c>.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The id, help or help URL is blank, the criteria are null or empty, a criterion is not
        /// <c>major.minor.sub</c>, the level or impact is <see cref="A11yLevel.None"/> or <see cref="A11yImpact.None"/>,
        /// or the help URL is not a W3C Understanding page.
        /// </exception>
        public A11yRule(
            string id,
            IReadOnlyList<string> criteria,
            A11yLevel level,
            A11yImpact impact,
            string help,
            string helpUrl)
            : this(id, criteria, level, impact, help, helpUrl, false)
        {
        }

        /// <summary>
        /// Creates a rule an axe-core import registered. An imported best-practice rule may name no WCAG criterion and no
        /// conformance level, because axe tests it without one; every other rule keeps the checks of the public
        /// constructor. Only the importer calls this overload.
        /// </summary>
        /// <param name="id">Stable kebab-case id, for example <c>axe/color-contrast</c>. Not null or blank.</param>
        /// <param name="criteria">
        /// The WCAG 2.2 success criteria the rule tests; empty only for a best-practice rule. Every entry must be
        /// <c>major.minor.sub</c>.
        /// </param>
        /// <param name="level">The conformance level; <see cref="A11yLevel.None"/> only for a best-practice rule.</param>
        /// <param name="impact">How much a failure blocks a person. <see cref="A11yImpact.None"/> is rejected.</param>
        /// <param name="help">Plain-language explanation and fix. Not null or blank.</param>
        /// <param name="helpUrl">
        /// The W3C Understanding page, or the help URL axe gave for a best-practice rule. Not null or blank, and an
        /// absolute http or https URL.
        /// </param>
        /// <param name="allowBestPractice">True to allow no criterion and no level, as an axe best-practice rule has.</param>
        /// <exception cref="ArgumentException">
        /// A string is blank, a criterion is not <c>major.minor.sub</c>, the impact is
        /// <see cref="A11yImpact.None"/>, the level is <see cref="A11yLevel.None"/> without the best-practice flag, or a
        /// help URL is not the expected page.
        /// </exception>
        internal A11yRule(
            string id,
            IReadOnlyList<string> criteria,
            A11yLevel level,
            A11yImpact impact,
            string help,
            string helpUrl,
            bool allowBestPractice)
        {
            ValidateIdentity(id, criteria, level, impact, allowBestPractice);
            ValidateHelp(help, helpUrl, allowBestPractice);
            ValidateCriteriaEntries(criteria);

            List<string> copy = new List<string>(criteria.Count);
            foreach (string criterion in criteria)
            {
                copy.Add(criterion);
            }

            Id = id;
            _criteria = copy;
            this.level = level;
            this.impact = impact;
            Help = help;
            HelpUrl = helpUrl;
        }

        /// <summary>The WCAG 2.2 success criteria the rule tests, in the order the rule named them.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Criteria { get { return _criteria.AsReadOnly(); } }

        /// <summary>Plain-language explanation and fix.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Help { get; }

        /// <summary>The W3C Understanding page for the criterion.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string HelpUrl { get; }

        /// <summary>Stable kebab-case id, for example <c>img-alt</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>How much a failure blocks a person.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public A11yImpact impact { get; }

        /// <summary>The WCAG conformance level.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public A11yLevel level { get; }

        /// <summary>Renders the rule as <c>id (criteria, level)</c>.</summary>
        /// <returns>The readable label.</returns>
        public override string ToString()
        {
            return Id + " (" + string.Join(", ", _criteria) + ", " + level + ")";
        }

        /// <summary>Requires at least one well-formed criterion entry.</summary>
        /// <param name="criteria">The criteria to check.</param>
        /// <exception cref="ArgumentException">A criterion is null, blank or not major.minor.sub.</exception>
        private static void ValidateCriteriaEntries(IReadOnlyList<string> criteria)
        {
            for (int i = 0; i < criteria.Count; i++)
            {
                string criterion = criteria[i];
                if (string.IsNullOrWhiteSpace(criterion) || !CriterionPattern.IsMatch(criterion))
                {
                    throw new ArgumentException(
                        "The WCAG success criterion '" + criterion + "' is not major.minor.sub, for example 1.1.1.",
                        nameof(criteria));
                }
            }
        }

        /// <summary>Requires non-blank help text and a help URL with the expected shape.</summary>
        /// <param name="help">The help text.</param>
        /// <param name="helpUrl">The help URL.</param>
        /// <param name="allowBestPractice">True when an absolute web URL is enough.</param>
        /// <exception cref="ArgumentException">A string is blank or the help URL is not the expected page.</exception>
        private static void ValidateHelp(string help, string helpUrl, bool allowBestPractice)
        {
            if (string.IsNullOrWhiteSpace(help))
            {
                throw new ArgumentException("A rule needs help text.", nameof(help));
            }
            if (string.IsNullOrWhiteSpace(helpUrl))
            {
                throw new ArgumentException("A rule needs a help URL.", nameof(helpUrl));
            }
            if (!allowBestPractice && !helpUrl.StartsWith(HelpUrlPrefix, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "A rule help URL must start with " + HelpUrlPrefix + ".",
                    nameof(helpUrl));
            }
            if (allowBestPractice
                && !helpUrl.StartsWith("https://", StringComparison.Ordinal)
                && !helpUrl.StartsWith("http://", StringComparison.Ordinal))
            {
                throw new ArgumentException("A rule help URL must be an absolute web URL.", nameof(helpUrl));
            }
        }

        /// <summary>Requires an id, a criteria list and a non-None level and impact.</summary>
        /// <param name="id">The rule id.</param>
        /// <param name="criteria">The criteria list.</param>
        /// <param name="level">The conformance level.</param>
        /// <param name="impact">The impact.</param>
        /// <param name="allowBestPractice">True to allow no criterion and no level.</param>
        /// <exception cref="ArgumentException">A value is missing or not allowed for a best-practice rule.</exception>
        private static void ValidateIdentity(
            string id,
            IReadOnlyList<string> criteria,
            A11yLevel level,
            A11yImpact impact,
            bool allowBestPractice)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A rule needs an id.", nameof(id));
            }
            if (criteria == null)
            {
                throw new ArgumentException("A rule needs a criteria list; use an empty one for a best-practice rule.", nameof(criteria));
            }
            if (criteria.Count == 0 && !allowBestPractice)
            {
                throw new ArgumentException("A rule needs at least one WCAG success criterion.", nameof(criteria));
            }
            if (level == A11yLevel.None && !allowBestPractice)
            {
                throw new ArgumentException("A rule needs a conformance level of A or AA.", nameof(level));
            }
            if (impact == A11yImpact.None)
            {
                throw new ArgumentException("A rule needs an impact.", nameof(impact));
            }
        }
    }
}
