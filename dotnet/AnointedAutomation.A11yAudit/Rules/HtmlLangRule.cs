// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 3.1.1: the page must say which language it is written in.</summary>
    internal sealed class HtmlLangRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal HtmlLangRule()
            : base(
                "html-lang",
                new[] { "3.1.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Set the page language, for example <html lang=\"en\">.",
                "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page")
        {
        }

        /// <summary>Reports a missing, blank or malformed <c>lang</c> on the root element.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the language is unusable, otherwise none.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            HtmlElement? html = null;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "html", StringComparison.Ordinal))
                {
                    html = document.AllElements[i];
                    break;
                }
            }

            HtmlElement target = html == null ? document.Root : html;
            string? lang = target.GetAttribute("lang");
            if (lang != null && IsLanguageTag(lang))
            {
                return findings;
            }

            string message = lang == null
                ? "The page does not say which language it is in. Add lang to the <html> element, for example lang=\"en\"."
                : "The lang value \"" + lang.Trim() + "\" is not a language tag such as \"en\" or \"en-GB\".";
            findings.Add(RuleSupport.Failed(Rule, document, context, target, message));
            return findings;
        }

        /// <summary>Tells whether a value looks like a BCP 47 language tag.</summary>
        /// <param name="value">The <c>lang</c> value.</param>
        /// <returns>True for two or three letters, then optional subtags of one to eight letters or digits.</returns>
        private static bool IsLanguageTag(string value)
        {
            string trimmed = value.Trim();
            if (trimmed.Length < 2)
            {
                return false;
            }

            string[] parts = trimmed.Split('-');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length < 1 || part.Length > 8)
                {
                    return false;
                }
                for (int c = 0; c < part.Length; c++)
                {
                    if (!char.IsLetterOrDigit(part[c]))
                    {
                        return false;
                    }
                }
            }

            return parts[0].Length == 2 || parts[0].Length == 3;
        }
    }
}
