// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The one finding order the kit uses: source line, then column, then rule id ordinal, so a report reads top to
    /// bottom of the page and two findings on one element always read in the same order. The engine and every result
    /// type sort with this comparer, so they cannot disagree.
    /// </summary>
    internal static class A11yFindingOrder
    {
        /// <summary>Orders findings by line, then column, then rule id ordinal.</summary>
        /// <param name="left">The first finding.</param>
        /// <param name="right">The second finding.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        internal static int Compare(A11yFinding left, A11yFinding right)
        {
            int byLine = left.line.CompareTo(right.line);
            if (byLine != 0)
            {
                return byLine;
            }

            int byColumn = left.column.CompareTo(right.column);
            if (byColumn != 0)
            {
                return byColumn;
            }

            return string.CompareOrdinal(left.RuleId, right.RuleId);
        }

        /// <summary>Sorts a list of findings with <see cref="Compare"/> in place.</summary>
        /// <param name="findings">The findings to order. Not null.</param>
        internal static void Sort(List<A11yFinding> findings)
        {
            findings.Sort(Compare);
        }
    }
}
