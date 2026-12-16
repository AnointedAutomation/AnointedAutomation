// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// What a reconciliation matches by: the key field names records are bucketed by, and the inclusive absolute
    /// amount tolerance inside a bucket. The list of key fields is copied, so a later change by the caller does not
    /// change these options.
    /// </summary>
    public sealed class ReconciliationOptions
    {
        /// <summary>
        /// Creates the match configuration.
        /// </summary>
        /// <param name="keyFields">The key field names, in order; at least one, each non-empty and listed once.</param>
        /// <param name="tolerance">The inclusive absolute amount tolerance: two amounts match when <c>|right - left|</c> is at most this value.</param>
        /// <exception cref="ArgumentNullException"><paramref name="keyFields"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="keyFields"/> is empty, holds a null or empty name or a duplicate, or <paramref name="tolerance"/> is negative.</exception>
        public ReconciliationOptions(IReadOnlyList<string> keyFields, decimal tolerance)
        {
            if (keyFields == null)
            {
                throw new ArgumentNullException(nameof(keyFields));
            }

            if (keyFields.Count == 0)
            {
                throw new ArgumentException("At least one key field is required to match records.", nameof(keyFields));
            }

            if (tolerance < 0)
            {
                throw new ArgumentException(
                    "The tolerance " + tolerance + " is negative; it is an absolute distance of at least zero.",
                    nameof(tolerance));
            }

            List<string> copy = new List<string>(keyFields.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string field in keyFields)
            {
                if (field == null || field.Length == 0)
                {
                    throw new ArgumentException("A key field name cannot be null or empty.", nameof(keyFields));
                }

                if (!seen.Add(field))
                {
                    throw new ArgumentException(
                        "The key field '" + field + "' is listed more than once.",
                        nameof(keyFields));
                }

                copy.Add(field);
            }

            KeyFields = copy.AsReadOnly();
            Tolerance = tolerance;
        }

        /// <summary>Gets the key field names records are bucketed by, in the order given.</summary>
        public IReadOnlyList<string> KeyFields { get; }

        /// <summary>Gets the inclusive absolute amount tolerance: <c>|right - left| &lt;= Tolerance</c> is a match.</summary>
        public decimal Tolerance { get; }
    }
}
