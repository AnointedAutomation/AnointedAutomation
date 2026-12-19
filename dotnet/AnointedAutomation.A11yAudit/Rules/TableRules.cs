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

    /// <summary>WCAG 1.3.1: a list item must sit inside a list, or a screen reader does not announce it as one.</summary>
    internal sealed class ListItemRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ListItemRule()
            : base(
                "listitem",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Put every li element inside a ul, ol or menu element.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every list item whose parent is not a list.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per list item outside a list.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement item in Elements(document, "li"))
            {
                HtmlElement? parent = item.Parent;
                if (parent == null)
                {
                    continue;
                }

                string tag = parent.TagName;
                if (string.Equals(tag, "ul", StringComparison.Ordinal)
                    || string.Equals(tag, "ol", StringComparison.Ordinal)
                    || string.Equals(tag, "menu", StringComparison.Ordinal))
                {
                    continue;
                }

                string? role = parent.GetAttribute("role");
                if (role != null && string.Equals(role.Trim(), "list", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    item,
                    "This list item sits inside a <" + tag
                    + ">, not a list, so a screen reader does not read it as an item. Move it into a ul, ol or menu."));
            }

            return findings;
        }
    }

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
                findings.AddRange(CellFindings(document, context, table, headers));
            }

            return findings;
        }

        /// <summary>Reports every cell under a table whose headers attribute names an id missing from the table.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="table">The table to walk.</param>
        /// <param name="headers">The ids of the header cells of the table.</param>
        /// <returns>One finding per cell with a broken headers reference.</returns>
        private List<A11yFinding> CellFindings(HtmlDocument document, PageContext context, HtmlElement table, HashSet<string> headers)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(table);
            while (stack.Count > 0)
            {
                HtmlElement element = stack.Pop();
                string? broken = FirstBrokenHeader(element, headers);
                if (broken != null)
                {
                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "This cell names \"" + broken
                        + "\" in its headers attribute, but no header cell of this table has that id, so a screen reader cannot pair the cell with a header."));
                }

                PushChildren(stack, element);
            }

            return findings;
        }

        /// <summary>Finds the first id named by a cell's headers attribute that is not a header id of its table.</summary>
        /// <param name="element">The element to read.</param>
        /// <param name="headers">The ids of the header cells of the table.</param>
        /// <returns>The broken id, or null when the element is not a cell or every id exists.</returns>
        private static string? FirstBrokenHeader(HtmlElement element, HashSet<string> headers)
        {
            if (!string.Equals(element.TagName, "td", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "th", StringComparison.Ordinal))
            {
                return null;
            }

            string? value = element.GetAttribute("headers");
            if (value == null)
            {
                return null;
            }

            string[] parts = value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int p = 0; p < parts.Length; p++)
            {
                if (!headers.Contains(parts[p]))
                {
                    return parts[p];
                }
            }

            return null;
        }

        /// <summary>Reads the ids of the header cells of a table.</summary>
        /// <param name="table">The table to walk.</param>
        /// <returns>The non-blank ids of its th elements.</returns>
        private static HashSet<string> HeaderIds(HtmlElement table)
        {
            HashSet<string> headers = new HashSet<string>(StringComparer.Ordinal);
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(table);
            while (stack.Count > 0)
            {
                HtmlElement element = stack.Pop();
                if (string.Equals(element.TagName, "th", StringComparison.Ordinal))
                {
                    string? id = element.GetAttribute("id");
                    if (id != null && id.Trim().Length > 0)
                    {
                        headers.Add(id);
                    }
                }

                PushChildren(stack, element);
            }

            return headers;
        }

        /// <summary>Pushes the children of an element onto a stack, last child first, so a pop reads document order.</summary>
        /// <param name="stack">The stack to fill.</param>
        /// <param name="element">The element whose children to push.</param>
        private static void PushChildren(Stack<HtmlElement> stack, HtmlElement element)
        {
            for (int i = element.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(element.Children[i]);
            }
        }
    }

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

                if (!NeedsCaption(table))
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

        /// <summary>Tells whether a table has a header cell and no caption element.</summary>
        /// <param name="table">The table to walk.</param>
        /// <returns>True when the table counts as a captioned data table candidate.</returns>
        private static bool NeedsCaption(HtmlElement table)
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

            return hasHeader && !hasCaption;
        }
    }

    /// <summary>WCAG 1.3.1: a scope attribute is valid on a header cell only, and only with the four values HTML defines.</summary>
    internal sealed class ScopeAttrValidRule : PageRuleBase
    {
        /// <summary>The values a scope attribute may carry.</summary>
        private static readonly HashSet<string> Values = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "row", "col", "rowgroup", "colgroup"
        };

        /// <summary>Creates the rule.</summary>
        internal ScopeAttrValidRule()
            : base(
                "scope-attr-valid",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Put scope on a th element only, with the value row, col, rowgroup or colgroup.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every scope on a non-header cell and every header cell with an unknown scope value.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per invalid scope attribute.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? scope = element.GetAttribute("scope");
                if (scope == null || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (!string.Equals(element.TagName, "th", StringComparison.Ordinal))
                {
                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "This <" + element.TagName
                        + "> carries a scope attribute, which HTML allows on a th element only. Move the scope to the header cell or remove it."));
                    continue;
                }

                if (Values.Contains(scope.Trim()))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The scope value \"" + scope.Trim()
                    + "\" is not row, col, rowgroup or colgroup, so a screen reader ignores it."));
            }

            return findings;
        }
    }
}
