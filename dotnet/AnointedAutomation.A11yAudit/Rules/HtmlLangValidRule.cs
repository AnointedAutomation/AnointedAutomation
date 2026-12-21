// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 3.1.1 and 3.1.2: a language tag must be a real BCP 47 tag, on the page and on any part of it.</summary>
    internal sealed class HtmlLangValidRule : PageRuleBase
    {
        /// <summary>The BCP 47 syntax: language, optional script, optional region and optional variants.</summary>
        private static readonly Regex LanguageTag = new Regex(
            "^[A-Za-z]{2,3}(-[A-Za-z]{4})?(-([A-Za-z]{2}|[0-9]{3}))?(-([A-Za-z0-9]{5,8}|[0-9][A-Za-z0-9]{3}))*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        /// <summary>Creates the rule.</summary>
        internal HtmlLangValidRule()
            : base(
                "html-lang-valid",
                new[] { "3.1.1", "3.1.2" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Use a real language tag, for example en, en-GB or fr-CA.",
                "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page")
        {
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
                if (lang == null || lang.Trim().Length == 0 || IsLanguageTag(lang.Trim()))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The lang value \"" + lang.Trim() + "\" is not a language tag such as en or en-GB, so a screen reader cannot pick a voice."));
            }

            return findings;
        }

        /// <summary>Tells whether a value follows the BCP 47 syntax the kit checks.</summary>
        /// <param name="value">The trimmed tag.</param>
        /// <returns>True when the pattern matches.</returns>
        internal static bool IsLanguageTag(string value)
        {
            return LanguageTag.IsMatch(value);
        }
    }
}
