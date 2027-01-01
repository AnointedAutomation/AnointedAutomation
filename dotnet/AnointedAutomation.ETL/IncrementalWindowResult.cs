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
    /// <summary>The outcome of one processed window.</summary>
    public sealed class IncrementalWindowResult
    {
        /// <summary>Creates a window result.</summary>
        /// <param name="lowerBoundExclusive">Window lower bound.</param>
        /// <param name="upperBoundInclusive">Window upper bound.</param>
        /// <param name="recordsRead">Records returned by the source.</param>
        /// <param name="written">Rows written.</param>
        /// <param name="skipped">Rows skipped by dedupe, version or dry run.</param>
        /// <param name="quarantined">Rows quarantined.</param>
        /// <param name="failed">Rows that failed.</param>
        /// <param name="unresolved">Rows with unknown write outcomes.</param>
        /// <param name="tombstones">Explicit tombstones reported but not deleted.</param>
        /// <param name="verified">True when every written row was read back.</param>
        /// <param name="advanced">True when the watermark advanced past the lower bound.</param>
        public IncrementalWindowResult(IncrementalCursor lowerBoundExclusive, IncrementalCursor upperBoundInclusive, int recordsRead, int written, int skipped, int quarantined, int failed, int unresolved, int tombstones, bool verified, bool advanced)
        {
            if (recordsRead < 0 || written < 0 || skipped < 0 || quarantined < 0 || failed < 0 || unresolved < 0 || tombstones < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(recordsRead), "Counts must not be negative.");
            }

            if (written + skipped + quarantined + failed + unresolved + tombstones != recordsRead)
            {
                throw new ArgumentException("Window counts must account for every record exactly once.");
            }

            LowerBoundExclusive = lowerBoundExclusive;
            UpperBoundInclusive = upperBoundInclusive;
            RecordsRead = recordsRead;
            Written = written;
            Skipped = skipped;
            Quarantined = quarantined;
            Failed = failed;
            Unresolved = unresolved;
            Tombstones = tombstones;
            Verified = verified;
            Advanced = advanced;
        }

        /// <summary>Gets the window lower bound.</summary>
        public IncrementalCursor LowerBoundExclusive { get; }

        /// <summary>Gets the window upper bound.</summary>
        public IncrementalCursor UpperBoundInclusive { get; }

        /// <summary>Gets records returned by the source.</summary>
        public int RecordsRead { get; }

        /// <summary>Gets rows written.</summary>
        public int Written { get; }

        /// <summary>Gets rows skipped by dedupe, version or dry run.</summary>
        public int Skipped { get; }

        /// <summary>Gets rows quarantined.</summary>
        public int Quarantined { get; }

        /// <summary>Gets rows that failed.</summary>
        public int Failed { get; }

        /// <summary>Gets rows with unknown write outcomes.</summary>
        public int Unresolved { get; }

        /// <summary>Gets explicit tombstones reported but not deleted.</summary>
        public int Tombstones { get; }

        /// <summary>Gets whether every written row was read back.</summary>
        public bool Verified { get; }

        /// <summary>Gets whether the watermark advanced past the lower bound.</summary>
        public bool Advanced { get; }
    }

}
