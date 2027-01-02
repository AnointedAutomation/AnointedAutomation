// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.5.3: the words a person sees must be part of the name the page gives the control.</summary>
    internal sealed class LabelContentNameMismatchRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LabelContentNameMismatchRule()
            : base(
                "label-content-name-mismatch",
                new[] { "2.5.3" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Make the aria-label start with the words the control shows, so a command by voice works.",
                "https://www.w3.org/WAI/WCAG22/Understanding/label-in-name")
        {
        }

        /// <summary>Reports every named link or button whose visible words are missing from its name.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per control whose visible text is not in its name.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!IsNamedControl(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }
                if (!element.HasAttribute("aria-label") && !element.HasAttribute("aria-labelledby"))
                {
                    continue;
                }

                string visible = Normalize(element.TextContent());
                if (visible.Length == 0)
                {
                    continue;
                }

                AccessibleNameResult name = AccessibleName.Compute(document, element);
                if (Normalize(name.Name).Contains(visible, StringComparison.Ordinal))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The name \"" + name.Name + "\" does not hold the words \"" + element.TextContent()
                    + "\" that the control shows, so a person who speaks the label cannot start it. Start the name with those words."));
            }

            return findings;
        }

        /// <summary>Tells whether an element is a link or a button, by tag or by role.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a link or a button.</returns>
        private static bool IsNamedControl(HtmlElement element)
        {
            if (string.Equals(element.TagName, "a", StringComparison.Ordinal)
                || string.Equals(element.TagName, "button", StringComparison.Ordinal))
            {
                return true;
            }

            string role = AccessibleName.RoleOf(element);
            return string.Equals(role, "link", StringComparison.Ordinal)
                || string.Equals(role, "button", StringComparison.Ordinal);
        }

        /// <summary>Lower-cases the text, drops punctuation and collapses whitespace, so two names compare by their words.</summary>
        /// <param name="value">The text.</param>
        /// <returns>The normalized text.</returns>
        private static string Normalize(string value)
        {
            StringBuilder text = new StringBuilder(value.Length);
            bool pendingSpace = false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetterOrDigit(c))
                {
                    if (pendingSpace && text.Length > 0)
                    {
                        text.Append(' ');
                    }
                    pendingSpace = false;
                    text.Append(char.ToLowerInvariant(c));
                }
                else if (char.IsWhiteSpace(c))
                {
                    pendingSpace = true;
                }
            }

            return text.ToString();
        }
    }
}
