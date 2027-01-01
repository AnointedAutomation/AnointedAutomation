// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// A provider-neutral record with stable source identity and typed field values.
    /// </summary>
    public sealed class MigrationRecord
    {
        /// <summary>Creates a record.</summary>
        /// <param name="sourceKey">Stable source key; must not be blank.</param>
        /// <param name="fields">Field values keyed by field name.</param>
        /// <param name="sourceLineNumber">1-based source line/row number when known; otherwise 0.</param>
        public MigrationRecord(string sourceKey, IDictionary<string, FieldValue> fields, int sourceLineNumber)
        {
            if (string.IsNullOrWhiteSpace(sourceKey))
            {
                throw new ArgumentException("sourceKey is required.", nameof(sourceKey));
            }
            ArgumentNullException.ThrowIfNull(fields);
            if (sourceLineNumber < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sourceLineNumber), "sourceLineNumber must be >= 0.");
            }

            Dictionary<string, FieldValue> copy = new Dictionary<string, FieldValue>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, FieldValue> pair in fields)
            {
                if (string.IsNullOrEmpty(pair.Key))
                {
                    throw new ArgumentException("Field name must not be null or empty.", nameof(fields));
                }
                if (pair.Value == null)
                {
                    throw new ArgumentException("Field value must not be null; use FieldValue.Null()/Absent().", nameof(fields));
                }
                copy[pair.Key] = pair.Value;
            }

            SourceKey = sourceKey;
            Fields = new ReadOnlyDictionary<string, FieldValue>(copy);
            SourceLineNumber = sourceLineNumber;
        }

        /// <summary>Gets the typed fields.</summary>
        public IReadOnlyDictionary<string, FieldValue> Fields { get; }

        /// <summary>Gets the stable source key.</summary>
        public string SourceKey { get; }

        /// <summary>Gets the 1-based source line/row number when known; otherwise 0.</summary>
        public int SourceLineNumber { get; }
    }
}
