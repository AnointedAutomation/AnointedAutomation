// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: a data table should have a caption that says what it holds. HTML cannot tell a layout table from a data table, so a person looks.</summary>
    internal sealed class TableCaptionRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal TableCaptionRule()
            : base(
                "table-caption",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Add a caption element to the table, or an aria-label that names what the table holds.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every table with header cells and no caption or name.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per data table without a caption.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement table in Elements(document, "table"))
            {
                if (RuleSupport.HasName(table))
                {
                    continue;
                }

                (bool hasHeader, bool hasCaption) = ScanTable(table);
                if (!hasHeader || hasCaption)
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    table,
                    "This table has header cells and no caption. Check that it is a data table, and add a caption or an aria-label that names what it holds."));
            }

            return findings;
        }

        /// <summary>Finds whether a table holds a caption and a header cell.</summary>
        /// <param name="table">The table to scan.</param>
        /// <returns>True flags for a header cell and a caption.</returns>
        private static (bool HasHeader, bool HasCaption) ScanTable(HtmlElement table)
        {
            bool hasCaption = false;
            bool hasHeader = false;
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(table);
            while (stack.Count > 0)
            {
                HtmlElement element = stack.Pop();
                if (string.Equals(element.TagName, "caption", StringComparison.Ordinal))
                {
                    hasCaption = true;
                }
                if (string.Equals(element.TagName, "th", StringComparison.Ordinal))
                {
                    hasHeader = true;
                }

                for (int i = element.Children.Count - 1; i >= 0; i--)
                {
                    stack.Push(element.Children[i]);
                }
            }

            return (hasHeader, hasCaption);
        }
    }
}
