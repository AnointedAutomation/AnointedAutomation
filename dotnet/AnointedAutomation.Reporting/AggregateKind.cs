// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// The kind of aggregate a <see cref="ReportColumn"/> computes over a group's rows.
    /// </summary>
    public enum AggregateKind
    {
        /// <summary>Counts rows, or non-null values of a field.</summary>
        Count = 0,

        /// <summary>Sums decimal values.</summary>
        Sum = 1,

        /// <summary>Finds the minimum decimal value.</summary>
        Min = 2,

        /// <summary>Finds the maximum decimal value.</summary>
        Max = 3,

        /// <summary>Averages decimal values: sum divided by non-null count.</summary>
        Average = 4
    }
}
