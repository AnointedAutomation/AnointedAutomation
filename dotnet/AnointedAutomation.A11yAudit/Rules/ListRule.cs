// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 1.3.1: a list may hold only list items, so a screen reader says how many items it has.</summary>
    internal sealed class ListRule : PageRuleBase
    {
        /// <summary>The children a list may hold without being a list item.</summary>
        private static readonly HashSet<string> AllowedChildren = new HashSet<string>(StringComparer.Ordinal)
        {
            "li", "script", "template"
        };

        /// <summary>Creates the rule.</summary>
        internal ListRule()
            : base(
                "list",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Put every child of a ul or ol inside an li element.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every list with a direct child that is not a list item.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per affected list.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!IsList(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                for (int c = 0; c < element.Children.Count; c++)
                {
                    HtmlElement child = element.Children[c];
                    if (AllowedChildren.Contains(child.TagName))
                    {
                        continue;
                    }

                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "This list holds a <" + child.TagName
                        + "> directly, so a screen reader may not read it as a list. Wrap the child in an li element."));
                    break;
                }
            }

            return findings;
        }

        /// <summary>Tells whether an element is a list.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for ul, ol and the elements with a list role.</returns>
        private static bool IsList(HtmlElement element)
        {
            if (string.Equals(element.TagName, "ul", StringComparison.Ordinal)
                || string.Equals(element.TagName, "ol", StringComparison.Ordinal)
                || string.Equals(element.TagName, "menu", StringComparison.Ordinal))
            {
                return true;
            }

            string? role = element.GetAttribute("role");
            return role != null && string.Equals(role.Trim(), "list", StringComparison.OrdinalIgnoreCase);
        }
    }
}
