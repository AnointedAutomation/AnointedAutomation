// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Normalizes, checks and de-duplicates text records. Input records are never mutated or deleted.
    /// </summary>
    public sealed class DataQualityEngine
    {
        private readonly NormalizationPlan plan;
        private readonly List<IFieldCheck> checks = new List<IFieldCheck>();

        /// <summary>
        /// Creates an engine with one normalization plan and the field checks to run.
        /// </summary>
        /// <param name="plan">The normalization plan applied to every field value.</param>
        /// <param name="checks">The field checks to run on every record.</param>
        /// <exception cref="ArgumentNullException"><paramref name="plan"/> or <paramref name="checks"/> is null.</exception>
        public DataQualityEngine(NormalizationPlan plan, IEnumerable<IFieldCheck> checks)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (checks == null)
            {
                throw new ArgumentNullException(nameof(checks));
            }

            this.plan = plan;
            foreach (IFieldCheck check in checks)
            {
                this.checks.Add(check);
            }
        }

        /// <summary>Gets the normalization plan this engine applies.</summary>
        public NormalizationPlan Plan
        {
            get { return plan; }
        }

        /// <summary>Gets the field checks this engine runs, in the order provided.</summary>
        public IReadOnlyList<IFieldCheck> Checks
        {
            get { return checks; }
        }

        /// <summary>
        /// Normalizes every field value of one record with the plan and returns a new record. The input record is
        /// never mutated.
        /// </summary>
        /// <param name="record">The record to normalize, keyed by field name.</param>
        /// <returns>A new record with every value normalized.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
        public IReadOnlyDictionary<string, string?> Normalize(IReadOnlyDictionary<string, string?> record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            Dictionary<string, string?> result = new Dictionary<string, string?>(record.Count);
            foreach (KeyValuePair<string, string?> entry in record)
            {
                result[entry.Key] = plan.Normalize(entry.Value);
            }

            return result;
        }

        /// <summary>
        /// Runs every field check on one record and returns the findings. Null field values pass unless the check
        /// itself requires a value.
        /// </summary>
        /// <param name="record">The record to check, keyed by field name.</param>
        /// <returns>The findings, in check order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
        public IReadOnlyList<QualityFinding> Check(IReadOnlyDictionary<string, string?> record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            List<QualityFinding> findings = new List<QualityFinding>();
            foreach (IFieldCheck check in checks)
            {
                string? value = record.TryGetValue(check.Field, out string? fieldValue) ? fieldValue : null;
                QualityFinding? finding = check.Check(value);
                if (finding != null)
                {
                    findings.Add(finding);
                }
            }

            return findings;
        }

        /// <summary>
        /// Normalizes every record, groups them by the given key fields and reports the groups that hold more than
        /// one record. Input records are never mutated.
        /// </summary>
        /// <param name="records">The records to examine, keyed by field name.</param>
        /// <param name="keyFields">The field names that form the composite duplicate key.</param>
        /// <returns>A report of every duplicate group.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="records"/> or <paramref name="keyFields"/> is null.</exception>
        public DuplicateReport FindDuplicates(IReadOnlyList<IReadOnlyDictionary<string, string?>> records, params string[] keyFields)
        {
            if (records == null)
            {
                throw new ArgumentNullException(nameof(records));
            }

            if (keyFields == null)
            {
                throw new ArgumentNullException(nameof(keyFields));
            }

            Dictionary<string, List<IReadOnlyDictionary<string, string?>>> groups = new Dictionary<string, List<IReadOnlyDictionary<string, string?>>>();
            Dictionary<string, IReadOnlyDictionary<string, string?>> keys = new Dictionary<string, IReadOnlyDictionary<string, string?>>();
            int totalRecords = 0;

            foreach (IReadOnlyDictionary<string, string?> record in records)
            {
                if (record == null)
                {
                    continue;
                }

                totalRecords++;

                Dictionary<string, string?> key = new Dictionary<string, string?>();
                List<string?> keyValues = new List<string?>();
                foreach (string field in keyFields)
                {
                    string? value = record.TryGetValue(field, out string? fieldValue) ? fieldValue : null;
                    string? normalizedValue = plan.Normalize(value);
                    key[field] = normalizedValue;
                    keyValues.Add(normalizedValue);
                }

                string groupKey = string.Join("\u001F", keyValues);

                if (!groups.TryGetValue(groupKey, out List<IReadOnlyDictionary<string, string?>>? group))
                {
                    group = new List<IReadOnlyDictionary<string, string?>>();
                    groups[groupKey] = group;
                    keys[groupKey] = key;
                }

                group.Add(record);
            }

            List<DuplicateGroup> duplicateGroups = new List<DuplicateGroup>();

            foreach (KeyValuePair<string, List<IReadOnlyDictionary<string, string?>>> entry in groups)
            {
                if (entry.Value.Count > 1)
                {
                    duplicateGroups.Add(new DuplicateGroup(keys[entry.Key], entry.Value));
                }
            }

            return new DuplicateReport(duplicateGroups, totalRecords);
        }
    }
}
