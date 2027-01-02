// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 1.3.1: the content belongs in landmarks, so a screen reader can move between the parts of the page. HTML
    /// cannot know whether a loose paragraph is meant as content, so the rule asks a person to look.
    /// </summary>
    internal sealed class RegionRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal RegionRule()
            : base(
                "region",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Put every part of the page inside a landmark such as header, nav, main, aside or footer.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports the first text of the page that sits outside every landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding, or none when all text sits in a landmark.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (element.OwnText.Trim().Length == 0 || !IsOutsideLandmarks(element))
                {
                    continue;
                }

                if (RuleSupport.IsHidden(element) || !IsTextElement(element) || IsSkipLink(element))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This text sits outside every landmark. Check that it belongs to a landmark such as main or footer, and move it if it does not."));
                return findings;
            }

            return findings;
        }

        /// <summary>Tells whether the element is outside every landmark of the page.</summary>
        /// <param name="element">The element to test.</param>
        /// <returns>True when neither the element nor an ancestor is a landmark.</returns>
        private static bool IsOutsideLandmarks(HtmlElement element)
        {
            HtmlElement? current = element;
            while (current != null)
            {
                if (string.Equals(current.TagName, "body", StringComparison.Ordinal)
                    || string.Equals(current.TagName, "html", StringComparison.Ordinal))
                {
                    return true;
                }

                if (RuleSupport.LandmarkRole(current).Length > 0)
                {
                    return false;
                }

                current = current.Parent;
            }

            return false;
        }

        /// <summary>Tells whether the element is an in-page link, which is the way past the blocks and not content.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a link whose href starts with a hash.</returns>
        private static bool IsSkipLink(HtmlElement element)
        {
            if (!string.Equals(element.TagName, "a", StringComparison.Ordinal))
            {
                return false;
            }

            string? href = element.GetAttribute("href");
            if (href == null)
            {
                return false;
            }

            string target = href.Trim();
            return target.Length > 1 && target[0] == '#';
        }

        /// <summary>Tells whether the element's own text is read as page text.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>False for a script, a style, the page title and the head metadata.</returns>
        private static bool IsTextElement(HtmlElement element)
        {
            return !string.Equals(element.TagName, "script", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "style", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "title", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "head", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "noscript", StringComparison.Ordinal);
        }
    }
}
