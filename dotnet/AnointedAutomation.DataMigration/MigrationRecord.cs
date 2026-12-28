// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.DataMigration
{
    /// <summary>
    /// One source row with a stable identity and a field dictionary. The engine never mutates the record or its
    /// fields; lineage is preserved through <see cref="Lineage"/> and never merged automatically.
    /// </summary>
    public sealed class MigrationRecord
    {
        /// <summary>
        /// Creates a migration record and keeps a read-only copy of its fields.
        /// </summary>
        /// <param name="sourceId">The stable non-empty source identity.</param>
        /// <param name="fields">The field values, keyed by field name; null means missing.</param>
        /// <param name="lineage">Optional source lineage preserved on the record; never merged automatically.</param>
        /// <exception cref="ArgumentNullException"><paramref name="sourceId"/> or <paramref name="fields"/> is null, or a field name is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="sourceId"/> or a field name is empty or white space.</exception>
        public MigrationRecord(string sourceId, IReadOnlyDictionary<string, string?> fields, object? lineage = null)
        {
            if (object.ReferenceEquals(sourceId, null))
            {
                throw new ArgumentNullException(nameof(sourceId));
            }

            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException("The source id must not be empty or white space, but it is '" + sourceId + "'.", nameof(sourceId));
            }

            if (object.ReferenceEquals(fields, null))
            {
                throw new ArgumentNullException(nameof(fields));
            }

            Dictionary<string, string?> copy = new Dictionary<string, string?>(fields.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, string?> entry in fields)
            {
                if (object.ReferenceEquals(entry.Key, null))
                {
                    throw new ArgumentNullException(nameof(fields), "A field name must not be null.");
                }

                if (string.IsNullOrWhiteSpace(entry.Key))
                {
                    throw new ArgumentException("A field name must not be empty or white space.", nameof(fields));
                }

                copy[entry.Key] = entry.Value;
            }

            SourceId = sourceId;
            Fields = copy.AsReadOnly();
            Lineage = lineage;
        }

        /// <summary>Gets the field values, keyed by field name; null means missing.</summary>
        public IReadOnlyDictionary<string, string?> Fields { get; }

        /// <summary>Gets optional source lineage preserved on the record; never merged automatically.</summary>
        public object? Lineage { get; }

        /// <summary>Gets the stable non-empty source identity.</summary>
        public string SourceId { get; }
    }
}
