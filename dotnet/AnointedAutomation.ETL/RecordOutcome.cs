// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Outcome for one source row.
    /// </summary>
    public enum RecordOutcomeKind
    {
        /// <summary>Not set.</summary>
        Unknown = 0,
        /// <summary>Row was written/committed by target.</summary>
        Written = 1,
        /// <summary>Row was intentionally skipped by explicit policy.</summary>
        Skipped = 2,
        /// <summary>Row was quarantined (validation/conversion issue) and not written.</summary>
        Quarantined = 3,
        /// <summary>Row failed.</summary>
        Failed = 4,
        /// <summary>Target outcome unknown (e.g. timeout after send) and must not be blindly retried.</summary>
        UnknownOutcome = 5,
        /// <summary>Row would be written (dry-run only).</summary>
        WouldWrite = 6,
        /// <summary>Row was ambiguous and requires review.</summary>
        Ambiguous = 7,
        /// <summary>Target write outcome is unknown and must be reconciled before retry.</summary>
        Unresolved = 8,
    }

    /// <summary>
    /// Per-row result.
    /// </summary>
    public sealed class RecordOutcome
    {
        /// <summary>Creates an outcome.</summary>
        public RecordOutcome(string sourceKey, RecordOutcomeKind kind, string? targetKey, string? message)
        {
            if (sourceKey == null)
            {
                throw new ArgumentNullException(nameof(sourceKey));
            }
            SourceKey = sourceKey;
            Kind = kind;
            TargetKey = targetKey;
            Message = message;
        }

        /// <summary>Outcome kind.</summary>
        public RecordOutcomeKind Kind { get; }
        /// <summary>Safe diagnostic message (no secrets/data values).</summary>
        public string? Message { get; }
        /// <summary>Source key.</summary>
        public string SourceKey { get; }
        /// <summary>Target key when known.</summary>
        public string? TargetKey { get; }
    }
}
