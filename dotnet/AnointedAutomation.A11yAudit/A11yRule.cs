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
        /// <summary>The one criterion format a rule may name: major.minor.sub, for example <c>1.1.1</c>.</summary>
        private static readonly Regex CriterionPattern = new Regex(
            "^\\d\\.\\d{1,2}\\.\\d{1,2}$",
            RegexOptions.CultureInvariant);

        /// <summary>The W3C Understanding page every help URL must sit under.</summary>
        private const string HelpUrlPrefix = "https://www.w3.org/WAI/WCAG22/Understanding/";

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
            ValidateId(id);
            ValidateCriteriaNotNull(criteria);
            ValidateCriteriaCount(criteria, allowBestPractice);
            ValidateLevel(level, allowBestPractice);
            ValidateImpact(impact);
            ValidateHelp(help);
            ValidateHelpUrl(helpUrl, allowBestPractice);

            Id = id;
            _criteria = CopyCriteria(criteria);
            this.level = level;
            this.impact = impact;
            Help = help;
            HelpUrl = helpUrl;
        }

        /// <summary>Throws when the rule id is blank.</summary>
        /// <param name="id">The id to validate.</param>
        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A rule needs an id.", nameof(id));
            }
        }

        /// <summary>Throws when the criteria list is null.</summary>
        /// <param name="criteria">The criteria list to validate.</param>
        private static void ValidateCriteriaNotNull(IReadOnlyList<string> criteria)
        {
            if (criteria == null)
            {
                throw new ArgumentException("A rule needs a criteria list; use an empty one for a best-practice rule.", nameof(criteria));
            }
        }

        /// <summary>Throws when a non-best-practice rule has no criterion.</summary>
        /// <param name="criteria">The criteria list to validate.</param>
        /// <param name="allowBestPractice">True when an empty list is allowed.</param>
        private static void ValidateCriteriaCount(IReadOnlyList<string> criteria, bool allowBestPractice)
        {
            if (criteria.Count == 0 && !allowBestPractice)
            {
                throw new ArgumentException("A rule needs at least one WCAG success criterion.", nameof(criteria));
            }
        }

        /// <summary>Throws when a non-best-practice rule has no conformance level.</summary>
        /// <param name="level">The level to validate.</param>
        /// <param name="allowBestPractice">True when None is allowed.</param>
        private static void ValidateLevel(A11yLevel level, bool allowBestPractice)
        {
            if (level == A11yLevel.None && !allowBestPractice)
            {
                throw new ArgumentException("A rule needs a conformance level of A or AA.", nameof(level));
            }
        }

        /// <summary>Throws when the impact is <see cref="A11yImpact.None"/>.</summary>
        /// <param name="impact">The impact to validate.</param>
        private static void ValidateImpact(A11yImpact impact)
        {
            if (impact == A11yImpact.None)
            {
                throw new ArgumentException("A rule needs an impact.", nameof(impact));
            }
        }

        /// <summary>Throws when the help text is blank.</summary>
        /// <param name="help">The help text to validate.</param>
        private static void ValidateHelp(string help)
        {
            if (string.IsNullOrWhiteSpace(help))
            {
                throw new ArgumentException("A rule needs help text.", nameof(help));
            }
        }

        /// <summary>Throws when the help URL is blank or the wrong kind of URL.</summary>
        /// <param name="helpUrl">The help URL to validate.</param>
        /// <param name="allowBestPractice">True when an absolute http(s) URL is enough.</param>
        private static void ValidateHelpUrl(string helpUrl, bool allowBestPractice)
        {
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

        /// <summary>Copies the criteria, rejecting any that are not <c>major.minor.sub</c>.</summary>
        /// <param name="criteria">The criteria to validate and copy.</param>
        /// <returns>A copy of the criteria.</returns>
        private static List<string> CopyCriteria(IReadOnlyList<string> criteria)
        {
            List<string> copy = new List<string>(criteria.Count);
            foreach (string criterion in criteria)
            {
                if (string.IsNullOrWhiteSpace(criterion) || !CriterionPattern.IsMatch(criterion))
                {
                    throw new ArgumentException(
                        "The WCAG success criterion '" + criterion + "' is not major.minor.sub, for example 1.1.1.",
                        nameof(criteria));
                }
                copy.Add(criterion);
            }
            return copy;
        }

        /// <summary>Stable kebab-case id, for example <c>img-alt</c>.</summary>
        public string Id { get; }

        /// <summary>The WCAG 2.2 success criteria the rule tests, in the order the rule named them.</summary>
        public IReadOnlyList<string> Criteria { get { return _criteria.AsReadOnly(); } }

        /// <summary>The WCAG conformance level.</summary>
        public A11yLevel level { get; }

        /// <summary>How much a failure blocks a person.</summary>
        public A11yImpact impact { get; }

        /// <summary>Plain-language explanation and fix.</summary>
        public string Help { get; }

        /// <summary>The W3C Understanding page for the criterion.</summary>
        public string HelpUrl { get; }

        /// <summary>Renders the rule as <c>id (criteria, level)</c>.</summary>
        /// <returns>The readable label.</returns>
        public override string ToString()
        {
            return Id + " (" + string.Join(", ", _criteria) + ", " + level + ")";
        }
    }
}
