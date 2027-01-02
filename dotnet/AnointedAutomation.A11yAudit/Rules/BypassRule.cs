// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 2.4.1: a keyboard user must be able to skip the blocks that repeat on every page. A page without a main
    /// landmark needs an in-page link near the start of the tab order.
    /// </summary>
    internal sealed class BypassRule : PageRuleBase
    {
        /// <summary>How many focusable elements a skip link may sit behind and still count.</summary>
        private const int FocusableSearchLimit = 3;

        /// <summary>Creates the rule.</summary>
        internal BypassRule()
            : base(
                "bypass",
                new[] { "2.4.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Add a skip link as one of the first links on the page, for example <a href=\"#main\">Skip to content</a>, and give the target an id.",
                "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks")
        {
        }

        /// <summary>Reports a page with no main landmark and no working in-page link in its first three focusable elements.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the page offers no way past the blocks.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            int focusable = 0;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!RuleSupport.IsFocusable(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (string.Equals(RuleSupport.LandmarkRole(element), "main", StringComparison.Ordinal))
                {
                    return findings;
                }

                focusable++;
                if (focusable > FocusableSearchLimit)
                {
                    break;
                }

                if (IsWorkingSkipLink(element, document))
                {
                    return findings;
                }
            }

            if (HasMainLandmark(document))
            {
                return findings;
            }

            findings.Add(RuleSupport.Failed(
                Rule,
                document,
                context,
                RuleSupport.BodyOrRoot(document),
                "This page has no main landmark and no working skip link, so a keyboard user must tab through every menu item to reach the content."));
            return findings;
        }

        /// <summary>Tells whether the page has a main landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <returns>True when a main landmark is present and visible.</returns>
        private static bool HasMainLandmark(HtmlDocument document)
        {
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (string.Equals(RuleSupport.LandmarkRole(element), "main", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether an element is a working skip link: an in-page link whose target id exists.</summary>
        /// <param name="element">The link element to read.</param>
        /// <param name="document">The page, for id lookups.</param>
        /// <returns>True when the link's href names an existing id on the page.</returns>
        private static bool IsWorkingSkipLink(HtmlElement element, HtmlDocument document)
        {
            string? href = element.GetAttribute("href");
            if (href == null)
            {
                return false;
            }

            string target = href.Trim();
            return target.Length > 1 && target[0] == '#' && RuleSupport.HasIdOrName(document, target.Substring(1));
        }
    }
}
