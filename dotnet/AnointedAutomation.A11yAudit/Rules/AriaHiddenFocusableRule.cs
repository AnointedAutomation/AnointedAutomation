// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 4.1.2: a hidden subtree must not hold anything the keyboard can still reach.</summary>
    internal sealed class AriaHiddenFocusableRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaHiddenFocusableRule()
            : base(
                "aria-hidden-focusable",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove aria-hidden from the part that holds controls a keyboard can reach, or take the controls out of the tab order.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every focusable element inside an <c>aria-hidden="true"</c> subtree.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per focusable element a person can still tab to.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!InsideAriaHidden(element) || !IsReachable(element))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This control is inside a part of the page marked aria-hidden=\"true\", but a keyboard can still reach it, so focus disappears for a screen reader user. Remove aria-hidden or take the control out of the tab order."));
            }

            return findings;
        }

        /// <summary>Tells whether the element removes itself from the tab order with a negative tabindex.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when tabindex is a negative whole number.</returns>
        private static bool HasNegativeTabIndex(HtmlElement element)
        {
            string? tabindex = element.GetAttribute("tabindex");
            if (tabindex == null)
            {
                return false;
            }
            int value;
            return int.TryParse(tabindex.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value < 0;
        }

        /// <summary>Tells whether the element carries a tabindex attribute.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when tabindex is present.</returns>
        private static bool HasTabIndex(HtmlElement element)
        {
            return element.GetAttribute("tabindex") != null;
        }

        /// <summary>Tells whether the element or an ancestor sets <c>aria-hidden="true"</c>.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when the subtree is hidden from assistive technology.</returns>
        private static bool InsideAriaHidden(HtmlElement element)
        {
            HtmlElement? current = element;
            while (current != null)
            {
                string? ariaHidden = current.GetAttribute("aria-hidden");
                if (ariaHidden != null && string.Equals(ariaHidden.Trim(), "true", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                current = current.Parent;
            }

            return false;
        }

        /// <summary>Tells whether the element is explicitly disabled.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when disabled is present.</returns>
        private static bool IsExplicitlyDisabled(HtmlElement element)
        {
            return element.HasAttribute("disabled");
        }

        /// <summary>Tells whether the element is a hidden input.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for an input whose type is hidden.</returns>
        private static bool IsHiddenInput(HtmlElement element)
        {
            string? type = element.GetAttribute("type");
            return type != null
                && string.Equals(element.TagName, "input", StringComparison.Ordinal)
                && string.Equals(type.Trim(), "hidden", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Tells whether the element's tag is focusable without a tabindex.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for native controls, links with href, and summary.</returns>
        private static bool IsNativelyFocusable(HtmlElement element)
        {
            string tag = element.TagName;
            if (string.Equals(tag, "button", StringComparison.Ordinal)
                || string.Equals(tag, "input", StringComparison.Ordinal)
                || string.Equals(tag, "select", StringComparison.Ordinal)
                || string.Equals(tag, "textarea", StringComparison.Ordinal)
                || string.Equals(tag, "summary", StringComparison.Ordinal))
            {
                return true;
            }
            if (string.Equals(tag, "a", StringComparison.Ordinal) || string.Equals(tag, "area", StringComparison.Ordinal))
            {
                return element.HasAttribute("href");
            }
            return false;
        }

        /// <summary>Tells whether a keyboard can still focus the element.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a control that is neither disabled nor taken out of the tab order.</returns>
        private static bool IsReachable(HtmlElement element)
        {
            if (IsExplicitlyDisabled(element))
            {
                return false;
            }

            if (HasNegativeTabIndex(element))
            {
                return false;
            }

            if (!HasTabIndex(element) && !IsNativelyFocusable(element))
            {
                return false;
            }

            if (IsHiddenInput(element))
            {
                return false;
            }

            return true;
        }
    }
}
