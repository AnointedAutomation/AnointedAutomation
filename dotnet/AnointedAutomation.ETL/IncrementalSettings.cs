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
    /// <summary>Bounded overlap and retention policy for incremental extraction.</summary>
    public sealed class IncrementalSettings
    {
        /// <summary>Creates settings.</summary>
        /// <param name="overlap">Time overlap re-read before the watermark for timestamp cursors.</param>
        /// <param name="sequenceOverlap">Sequence positions re-read before the watermark for sequence cursors.</param>
        /// <param name="retentionStart">Oldest cursor the source still retains.</param>
        /// <param name="requireReadBackVerification">True when a watermark may advance only after target read-back verification.</param>
        public IncrementalSettings(TimeSpan overlap, long sequenceOverlap, IncrementalCursor retentionStart, bool requireReadBackVerification)
        {
            if (overlap < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(overlap), "Overlap must not be negative.");
            }

            if (sequenceOverlap < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sequenceOverlap), "Sequence overlap must not be negative.");
            }

            if (retentionStart == null)
            {
                throw new ArgumentNullException(nameof(retentionStart));
            }

            Overlap = overlap;
            SequenceOverlap = sequenceOverlap;
            RetentionStart = retentionStart;
            RequireReadBackVerification = requireReadBackVerification;
        }

        /// <summary>Gets the time overlap re-read before the watermark.</summary>
        public TimeSpan Overlap { get; }

        /// <summary>Gets the sequence positions re-read before the watermark.</summary>
        public long SequenceOverlap { get; }

        /// <summary>Gets the oldest cursor the source retains.</summary>
        public IncrementalCursor RetentionStart { get; }

        /// <summary>Gets whether watermarks require read-back verification.</summary>
        public bool RequireReadBackVerification { get; }

        /// <summary>Gets a stable policy text for plan hashing.</summary>
        public string Canonical
        {
            get
            {
                return Overlap.Ticks.ToString(CultureInfo.InvariantCulture) + "|" +
                    SequenceOverlap.ToString(CultureInfo.InvariantCulture) + "|" +
                    RetentionStart.Canonical + "|" +
                    (RequireReadBackVerification ? "1" : "0");
            }
        }
    }

}
