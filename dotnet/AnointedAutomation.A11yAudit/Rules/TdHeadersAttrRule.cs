// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: a headers attribute must name header cells of the same table.</summary>
    internal sealed class TdHeadersAttrRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal TdHeadersAttrRule()
            : base(
                "td-headers-attr",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Point the headers attribute of a cell at th elements of the same table only.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every cell whose headers attribute names an id that is not a header cell of its table.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per cell with a broken headers reference.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement table in Elements(document, "table"))
            {
                HashSet<string> headers = HeaderIds(table);
                foreach (HtmlElement cell in Descendants(table))
                {
                    CheckHeaders(document, context, cell, headers, findings);
                }
            }

            return findings;
        }

        /// <summary>Reports a cell whose headers attribute names an id outside its table's headers.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="cell">The cell to check.</param>
        /// <param name="headers">The header ids of the table.</param>
        /// <param name="findings">Where the findings go.</param>
        private void CheckHeaders(
            HtmlDocument document,
            PageContext context,
            HtmlElement cell,
            HashSet<string> headers,
            List<A11yFinding> findings)
        {
            if (!string.Equals(cell.TagName, "td", StringComparison.Ordinal)
                && !string.Equals(cell.TagName, "th", StringComparison.Ordinal))
            {
                return;
            }
            string? value = cell.GetAttribute("headers");
            if (value == null)
            {
                return;
            }

            string[] parts = value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int p = 0; p < parts.Length; p++)
            {
                if (headers.Contains(parts[p]))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    cell,
                    "This cell names \"" + parts[p]
                    + "\" in its headers attribute, but no header cell of this table has that id, so a screen reader cannot pair the cell with a header."));
                break;
            }
        }

        /// <summary>Walks an element and its descendants in document order.</summary>
        /// <param name="root">The first element.</param>
        /// <returns>The elements, root first.</returns>
        private static IEnumerable<HtmlElement> Descendants(HtmlElement root)
        {
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                HtmlElement element = stack.Pop();
                yield return element;
                for (int i = element.Children.Count - 1; i >= 0; i--)
                {
                    stack.Push(element.Children[i]);
                }
            }
        }

        /// <summary>Reads the ids of the header cells of one table.</summary>
        /// <param name="table">The table to read.</param>
        /// <returns>The header ids.</returns>
        private static HashSet<string> HeaderIds(HtmlElement table)
        {
            HashSet<string> headers = new HashSet<string>(StringComparer.Ordinal);
            foreach (HtmlElement element in Descendants(table))
            {
                if (!string.Equals(element.TagName, "th", StringComparison.Ordinal))
                {
                    continue;
                }
                string? id = element.GetAttribute("id");
                if (id != null && id.Trim().Length > 0)
                {
                    headers.Add(id);
                }
            }
            return headers;
        }
    }
}
