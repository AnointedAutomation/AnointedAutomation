// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 1.1.1, 2.4.4 and 4.1.2: a clickable area of an image map must say where it goes.</summary>
    internal sealed class AreaAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AreaAltRule()
            : base(
                "area-alt",
                new[] { "1.1.1", "2.4.4", "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Give every area in the image map alt text that says where it goes.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every clickable area with no name, and asks for a review when a template may supply one.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed area.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement area in Elements(document, "area"))
            {
                if (!area.HasAttribute("href"))
                {
                    continue;
                }

                AccessibleNameResult name = AccessibleName.Compute(document, area);
                if (name.Name.Length > 0)
                {
                    continue;
                }

                string message = "This area of the image map has no name, so a screen reader cannot say where it goes. Add alt text or an aria-label.";
                findings.Add(name.dynamic
                    ? RuleSupport.Review(Rule, context, area, message + " The page may fill the name in at run time, so check it in a browser.")
                    : RuleSupport.Failed(Rule, document, context, area, message));
            }

            return findings;
        }
    }

    /// <summary>WCAG 1.1.1: a file or moving picture embedded with <c>object</c> must say what it holds.</summary>
    internal sealed class ObjectAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ObjectAltRule()
            : base(
                "object-alt",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the embedded file a title, an aria-label or a short text description inside it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every object with no name and no text, and asks for a review when a template may supply one.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed object.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement element in Elements(document, "object"))
            {
                AccessibleNameResult name = AccessibleName.Compute(document, element);
                if (name.Name.Length > 0 || element.TextContent().Length > 0)
                {
                    continue;
                }

                string message = "This embedded file has no name and no text, so a screen reader gives no idea what it holds. Add a title, an aria-label or a short text description.";
                findings.Add(name.dynamic
                    ? RuleSupport.Review(Rule, context, element, message + " The page may fill the name in at run time, so check it in a browser.")
                    : RuleSupport.Failed(Rule, document, context, element, message));
            }

            return findings;
        }
    }

    /// <summary>WCAG 2.4.4: an empty anchor that goes nowhere only confuses the keyboard.</summary>
    internal sealed class EmptyLinkRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal EmptyLinkRule()
            : base(
                "empty-link",
                new[] { "2.4.4" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Delete the empty link, or give it text that says where it goes.",
                "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context")
        {
        }

        /// <summary>Reports every <c>a</c> with no href, no role, no name or id and no text.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per dead anchor.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                if (link.HasAttribute("href") || link.HasAttribute("role") || link.HasAttribute("name")
                    || link.HasAttribute("id"))
                {
                    continue;
                }
                if (link.TextContent().Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    link,
                    "This anchor has no link text and no address, so a keyboard user can land on nothing. Delete it or give it a destination and text."));
            }

            return findings;
        }
    }
}
