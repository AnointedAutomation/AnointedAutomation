// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>A half-open window of cursors: lower exclusive, upper inclusive.</summary>
    public sealed class IncrementalWindow
    {
        /// <summary>Creates a window.</summary>
        /// <param name="lowerBoundExclusive">First excluded cursor.</param>
        /// <param name="upperBoundInclusive">Last included cursor.</param>
        public IncrementalWindow(IncrementalCursor lowerBoundExclusive, IncrementalCursor upperBoundInclusive)
        {
            if (lowerBoundExclusive == null)
            {
                throw new ArgumentNullException(nameof(lowerBoundExclusive));
            }

            if (upperBoundInclusive == null)
            {
                throw new ArgumentNullException(nameof(upperBoundInclusive));
            }

            if (lowerBoundExclusive.Kind != upperBoundInclusive.Kind)
            {
                throw new ArgumentException("A window's bounds must use the same cursor policy.", nameof(upperBoundInclusive));
            }

            if (lowerBoundExclusive.CompareTo(upperBoundInclusive) >= 0)
            {
                throw new ArgumentException("The window lower bound must be before the upper bound.", nameof(upperBoundInclusive));
            }

            LowerBoundExclusive = lowerBoundExclusive;
            UpperBoundInclusive = upperBoundInclusive;
        }

        /// <summary>Gets the first excluded cursor.</summary>
        public IncrementalCursor LowerBoundExclusive { get; }

        /// <summary>Gets the last included cursor.</summary>
        public IncrementalCursor UpperBoundInclusive { get; }

        /// <summary>Gets whether a cursor falls in the window.</summary>
        /// <param name="cursor">Cursor to test.</param>
        /// <returns>True when the cursor is in the window.</returns>
        public bool Contains(IncrementalCursor cursor)
        {
            if (cursor == null)
            {
                throw new ArgumentNullException(nameof(cursor));
            }

            if (cursor.Kind != LowerBoundExclusive.Kind)
            {
                return false;
            }

            return LowerBoundExclusive.CompareTo(cursor) < 0 && cursor.CompareTo(UpperBoundInclusive) <= 0;
        }
    }

}
