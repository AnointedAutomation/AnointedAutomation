// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.ETL
{
    /// <summary>Shared per-row outcome and diagnostic helpers for adapters.</summary>
    internal static class RecordSupport
    {
        internal static string BatchRange(IReadOnlyList<MigrationRecord> batch)
        {
            if (batch.Count == 0) { return "<empty>"; }
            return batch[0].SourceKey + ".." + batch[batch.Count - 1].SourceKey + " (count=" + batch.Count.ToString(CultureInfo.InvariantCulture) + ")";
        }

        internal static string BatchRange(IReadOnlyList<RowResult> batch)
        {
            if (batch.Count == 0) { return "<empty>"; }
            return batch[0].SourceId + ".." + batch[batch.Count - 1].SourceId + " (count=" + batch.Count.ToString(CultureInfo.InvariantCulture) + ")";
        }

        internal static RecordOutcome? MissingKey(MigrationRecord record, string keyField)
        {
            if (!record.Fields.TryGetValue(keyField, out FieldValue? key) || key.Kind == FieldValueKind.Null || key.Kind == FieldValueKind.Absent)
            {
                return new RecordOutcome(record.SourceKey, RecordOutcomeKind.Quarantined, null, "Missing key field.");
            }
            return null;
        }

        internal static RecordOutcome UnknownOutcome(MigrationRecord record, string message)
        {
            return new RecordOutcome(record.SourceKey, RecordOutcomeKind.UnknownOutcome, record.SourceKey, message);
        }

        internal static RecordOutcome WouldWrite(MigrationRecord record)
        {
            return new RecordOutcome(record.SourceKey, RecordOutcomeKind.WouldWrite, record.SourceKey, null);
        }
    }
}
