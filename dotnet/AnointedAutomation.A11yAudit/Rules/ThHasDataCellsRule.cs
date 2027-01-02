// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: a header cell must have data cells, or a screen reader reads a header for nothing.</summary>
    internal sealed class ThHasDataCellsRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ThHasDataCellsRule()
            : base(
                "th-has-data-cells",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove a header cell that heads no data, or add the data cells it belongs to.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every header cell with no data cell in its row or in its column.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per header cell without data.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement table in Elements(document, "table"))
            {
                List<List<HtmlElement>> rows = Rows(table);
                for (int r = 0; r < rows.Count; r++)
                {
                    for (int c = 0; c < rows[r].Count; c++)
                    {
                        HtmlElement cell = rows[r][c];
                        if (!string.Equals(cell.TagName, "th", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        if (HasDataCell(rows, r, c))
                        {
                            continue;
                        }

                        findings.Add(RuleSupport.Failed(
                            Rule,
                            document,
                            context,
                            cell,
                            "This header cell has no data cell in its row or its column, so a screen reader reads a header that heads nothing."));
                    }
                }
            }

            return findings;
        }

        /// <summary>Tells whether a cell has a data cell in its own row or in its own column.</summary>
        /// <param name="rows">The rows of cells of the table.</param>
        /// <param name="rowIndex">The row of the header cell.</param>
        /// <param name="cellIndex">The position of the header cell in its row.</param>
        /// <returns>True when a td sits in that row or in that column.</returns>
        private static bool HasDataCell(List<List<HtmlElement>> rows, int rowIndex, int cellIndex)
        {
            for (int r = 0; r < rows.Count; r++)
            {
                List<HtmlElement> row = rows[r];
                for (int c = 0; c < row.Count; c++)
                {
                    if (!string.Equals(row[c].TagName, "td", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (r == rowIndex || c == cellIndex)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Reads the rows of a table, each as the cells it holds in document order.</summary>
        /// <param name="table">The table to read.</param>
        /// <returns>The rows, in document order.</returns>
        private static List<List<HtmlElement>> Rows(HtmlElement table)
        {
            List<List<HtmlElement>> rows = new List<List<HtmlElement>>();
            List<HtmlElement> current = new List<HtmlElement>();
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(table);
            while (stack.Count > 0)
            {
                HtmlElement element = stack.Pop();
                if (string.Equals(element.TagName, "tr", StringComparison.Ordinal))
                {
                    if (current.Count > 0)
                    {
                        rows.Add(current);
                    }
                    current = new List<HtmlElement>();
                }
                else if (string.Equals(element.TagName, "td", StringComparison.Ordinal)
                    || string.Equals(element.TagName, "th", StringComparison.Ordinal))
                {
                    current.Add(element);
                }

                for (int i = element.Children.Count - 1; i >= 0; i--)
                {
                    stack.Push(element.Children[i]);
                }
            }

            if (current.Count > 0)
            {
                rows.Add(current);
            }

            return rows;
        }
    }
}
