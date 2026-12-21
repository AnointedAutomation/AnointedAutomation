// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AnointedAutomation.A11yAudit.Html;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 3.1.1 and 3.1.2: a language tag must be a real BCP 47 tag, on the page and on any part of it.</summary>
    internal sealed class HtmlLangValidRule : PageRuleBase
    {
        /// <summary>The BCP 47 syntax: language, optional script, optional region and optional variants.</summary>
        private static readonly Regex LanguageTag = new Regex(
            "^[A-Za-z]{2,3}(-[A-Za-z]{4})?(-([A-Za-z]{2}|[0-9]{3}))?(-([A-Za-z0-9]{5,8}|[0-9][A-Za-z0-9]{3}))*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

        /// <summary>The language tag pattern this rule checks.</summary>
        private readonly Regex _languageTag;

        /// <summary>Creates the rule.</summary>
        internal HtmlLangValidRule()
            : this(LanguageTag)
        {
        }

        /// <summary>Creates the rule over a given language tag pattern, so a test can exercise a match timeout.</summary>
        /// <param name="languageTag">The language tag pattern.</param>
        /// <exception cref="ArgumentNullException"><paramref name="languageTag"/> is null.</exception>
        internal HtmlLangValidRule(Regex languageTag)
            : base(
                "html-lang-valid",
                new[] { "3.1.1", "3.1.2" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Use a real language tag, for example en, en-GB or fr-CA.",
                "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page")
        {
            if (languageTag == null)
            {
                throw new ArgumentNullException(nameof(languageTag));
            }

            _languageTag = languageTag;
        }

        /// <summary>Reports every <c>lang</c> attribute that is not a BCP 47 tag, one finding per attribute.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per bad language tag.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? lang = element.GetAttribute("lang");
                if (lang == null || lang.Trim().Length == 0)
                {
                    continue;
                }

                string trimmed = lang.Trim();
                bool? valid = IsLanguageTag(trimmed, context.PageUrl);
                if (valid == true)
                {
                    continue;
                }
                if (valid == null)
                {
                    findings.Add(RuleSupport.Review(
                        Rule,
                        context,
                        element,
                        "The language tag could not be checked because the match timed out. Check that the lang value is a real language tag such as en or en-GB."));
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The lang value \"" + trimmed + "\" is not a language tag such as en or en-GB, so a screen reader cannot pick a voice."));
            }

            return findings;
        }

        /// <summary>Checks one trimmed tag, catching a match timeout so the page audit continues.</summary>
        /// <param name="value">The trimmed tag.</param>
        /// <param name="pageUrl">The page being audited, for the warning log.</param>
        /// <returns>True when the tag matches, false when it does not, and null when the match timed out.</returns>
        private bool? IsLanguageTag(string value, string pageUrl)
        {
            try
            {
                return _languageTag.IsMatch(value);
            }
            catch (RegexMatchTimeoutException exception)
            {
                LogMessage.Warning(
                    "A11yAudit html-lang-valid could not check a language tag on " + pageUrl + " because the match timed out.",
                    exception);
                return null;
            }
        }
    }
}
