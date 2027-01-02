// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 2.5.8: a target must be at least 24 by 24 CSS pixels. Only an inline size can be read, so a failure needs
    /// an inline pixel size below 24, and a size in another unit asks a person to look.
    /// </summary>
    internal sealed class TargetSizeRule : PageRuleBase
    {

        /// <summary>How many links side by side make a row of links a person must hit.</summary>
        private const int AdjacentLinkCount = 3;
        /// <summary>The smallest target WCAG accepts, in CSS pixels.</summary>
        private const int SmallestTarget = 24;

        /// <summary>Creates the rule.</summary>
        internal TargetSizeRule()
            : base(
                "target-size",
                new[] { "2.5.8" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Make every link and button at least 24 by 24 CSS pixels, with space around it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum")
        {
        }

        /// <summary>Reports an inline target smaller than 24 by 24 pixels, and asks a person to look at an unmeasurable one.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per target the rule can judge.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!IsTarget(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                CheckSize(element, document, context, findings);
            }

            return findings;
        }

        private void CheckSize(HtmlElement element, HtmlDocument document, PageContext context, List<A11yFinding> findings)
        {
            string? style = element.GetAttribute("style");
            string? width = InlineStyle.Value(style, "width");
            string? height = InlineStyle.Value(style, "height");
            int? widthPixels = InlineStyle.PixelValue(width);
            int? heightPixels = InlineStyle.PixelValue(height);

            if (widthPixels < SmallestTarget)
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This target is " + widthPixels
                    + " pixels wide, below the 24 WCAG requires. Make it at least 24 by 24 pixels."));
                return;
            }

            if (heightPixels < SmallestTarget)
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This target is " + heightPixels
                    + " pixels tall, below the 24 WCAG requires. Make it at least 24 by 24 pixels."));
                return;
            }

            if (InlineStyle.HasOtherUnit(width) || InlineStyle.HasOtherUnit(height))
            {
                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This target is sized in a unit HTML cannot measure here. Check that it is at least 24 by 24 CSS pixels once the stylesheet applies."));
                return;
            }

            if (widthPixels != null || heightPixels != null)
            {
                return;
            }

            if (IsInLinkRow(element))
            {
                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This link sits in a row of links with no inline size. Check that each one is at least 24 by 24 CSS pixels."));
            }
        }

        private static bool HasTargetRole(HtmlElement element)
        {
            string? role = element.GetAttribute("role");
            return role != null
                && (string.Equals(role.Trim(), "button", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(role.Trim(), "link", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Tells whether a link is one of three or more links side by side in a list.</summary>
        /// <param name="element">The link to test.</param>
        /// <returns>True when the parent holds at least three links.</returns>
        private static bool IsInLinkRow(HtmlElement element)
        {
            HtmlElement? parent = element.Parent;
            if (parent == null)
            {
                return false;
            }

            if (!string.Equals(parent.TagName, "li", StringComparison.Ordinal)
                && !string.Equals(parent.TagName, "ul", StringComparison.Ordinal)
                && !string.Equals(parent.TagName, "ol", StringComparison.Ordinal)
                && !string.Equals(parent.TagName, "menu", StringComparison.Ordinal))
            {
                return false;
            }

            int links = 0;
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(parent);
            while (stack.Count > 0)
            {
                HtmlElement current = stack.Pop();
                if (string.Equals(current.TagName, "a", StringComparison.Ordinal) && current.HasAttribute("href"))
                {
                    links++;
                }

                for (int i = 0; i < current.Children.Count; i++)
                {
                    stack.Push(current.Children[i]);
                }
            }

            return links >= AdjacentLinkCount;
        }

        /// <summary>Tells whether an element is a target a person must hit.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a link, a button, a form control, a summary and the button and link roles.</returns>
        private static bool IsTarget(HtmlElement element)
        {
            string tag = element.TagName;
            if ((string.Equals(tag, "a", StringComparison.Ordinal) || string.Equals(tag, "area", StringComparison.Ordinal))
                && element.HasAttribute("href"))
            {
                return true;
            }

            if (string.Equals(tag, "button", StringComparison.Ordinal)
                || string.Equals(tag, "select", StringComparison.Ordinal)
                || string.Equals(tag, "textarea", StringComparison.Ordinal)
                || string.Equals(tag, "summary", StringComparison.Ordinal))
            {
                return true;
            }

            if (string.Equals(tag, "input", StringComparison.Ordinal))
            {
                string? type = element.GetAttribute("type");
                return type == null || !string.Equals(type.Trim(), "hidden", StringComparison.OrdinalIgnoreCase);
            }

            return HasTargetRole(element);
        }
    }
}
