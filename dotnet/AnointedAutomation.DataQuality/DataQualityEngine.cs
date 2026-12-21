// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Static data quality operations over a list of text records: normalize, check and find duplicates. Input
    /// rows are never mutated or deleted.
    /// </summary>
    public static class DataQualityEngine
    {

        /// <summary>
        /// Runs every field check on every row and returns the findings ordered by row, then check order. A field
        /// missing from a row is treated as null.
        /// </summary>
        /// <param name="rows">The rows to check, each keyed by field name.</param>
        /// <param name="checks">The field checks to run, in check order.</param>
        /// <returns>The findings, ordered by row and then check order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rows"/> or <paramref name="checks"/> is null.</exception>
        /// <exception cref="ArgumentException">A row or check at an index is null; the message names the index.</exception>
        public static IReadOnlyList<QualityFinding> Check(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            IReadOnlyList<IFieldCheck> checks)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            if (checks == null)
            {
                throw new ArgumentNullException(nameof(checks));
            }

            for (int checkIndex = 0; checkIndex < checks.Count; checkIndex++)
            {
                if (checks[checkIndex] == null)
                {
                    throw new ArgumentException("Check " + checkIndex + " is null.", nameof(checks));
                }
            }

            List<QualityFinding> findings = new List<QualityFinding>();
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                IReadOnlyDictionary<string, string?> row = rows[rowIndex];
                if (row == null)
                {
                    throw new ArgumentException("Row " + rowIndex + " is null.", nameof(rows));
                }

                for (int checkIndex = 0; checkIndex < checks.Count; checkIndex++)
                {
                    IFieldCheck check = checks[checkIndex];
                    string? value = row.TryGetValue(check.Field, out string? fieldValue) ? fieldValue : null;
                    string? code = check.Check(value);
                    if (code != null)
                    {
                        findings.Add(new QualityFinding(rowIndex, check.Field, check.RuleId, code));
                    }
                }
            }

            return findings.AsReadOnly();
        }

        /// <summary>
        /// Groups rows by a composite of the key fields with ordinal comparison. Rows with any blank key are
        /// excluded and listed in <see cref="DuplicateReport.BlankKeyRows"/>; only groups of two or more rows are
        /// returned. Input rows are never mutated or deleted.
        /// </summary>
        /// <param name="rows">The rows to examine, each keyed by field name.</param>
        /// <param name="keyFields">The field names that form the composite duplicate key, in key order.</param>
        /// <returns>The duplicate report.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rows"/> or <paramref name="keyFields"/> is null.</exception>
        /// <exception cref="ArgumentException">A row at an index is null, <paramref name="keyFields"/> is empty, or a key field name is blank.</exception>
        public static DuplicateReport FindDuplicates(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            IReadOnlyList<string> keyFields)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            if (keyFields == null)
            {
                throw new ArgumentNullException(nameof(keyFields));
            }

            if (keyFields.Count == 0)
            {
                throw new ArgumentException("At least one key field is required.", nameof(keyFields));
            }

            for (int keyIndex = 0; keyIndex < keyFields.Count; keyIndex++)
            {
                if (string.IsNullOrWhiteSpace(keyFields[keyIndex]))
                {
                    throw new ArgumentException("A key field name must not be blank.", nameof(keyFields));
                }
            }

            Dictionary<string, List<int>> rowsByKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            Dictionary<string, string[]> keyValuesByGroup = new Dictionary<string, string[]>(StringComparer.Ordinal);
            List<string> groupOrder = new List<string>();
            List<int> blankKeyRows = new List<int>();

            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                IReadOnlyDictionary<string, string?> row = rows[rowIndex];
                if (row == null)
                {
                    throw new ArgumentException("Row " + rowIndex + " is null.", nameof(rows));
                }

                string[] keyValues = new string[keyFields.Count];
                bool hasBlankKey = false;
                for (int keyIndex = 0; keyIndex < keyFields.Count; keyIndex++)
                {
                    string? value = row.TryGetValue(keyFields[keyIndex], out string? fieldValue) ? fieldValue : null;
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        hasBlankKey = true;
                        break;
                    }

                    keyValues[keyIndex] = value;
                }

                if (hasBlankKey)
                {
                    blankKeyRows.Add(rowIndex);
                    continue;
                }

                string groupKey = string.Join("\u001F", keyValues);
                if (!rowsByKey.TryGetValue(groupKey, out List<int>? groupRows))
                {
                    groupRows = new List<int>();
                    rowsByKey[groupKey] = groupRows;
                    keyValuesByGroup[groupKey] = keyValues;
                    groupOrder.Add(groupKey);
                }

                groupRows.Add(rowIndex);
            }

            List<DuplicateGroup> duplicateGroups = new List<DuplicateGroup>();
            for (int index = 0; index < groupOrder.Count; index++)
            {
                string groupKey = groupOrder[index];
                List<int> groupRows = rowsByKey[groupKey];
                if (groupRows.Count > 1)
                {
                    duplicateGroups.Add(new DuplicateGroup(keyValuesByGroup[groupKey], groupRows));
                }
            }

            return new DuplicateReport(
                duplicateGroups.AsReadOnly(),
                blankKeyRows.AsReadOnly(),
                rows.Count,
                rowsByKey.Count);
        }
        /// <summary>
        /// Normalizes every row with the per-field plan and returns new dictionaries. The input rows are never
        /// mutated.
        /// </summary>
        /// <param name="rows">The rows to normalize, each keyed by field name.</param>
        /// <param name="plan">The per-field normalization plan. Not null.</param>
        /// <returns>A new list of normalized rows, in input order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rows"/> or <paramref name="plan"/> is null.</exception>
        /// <exception cref="ArgumentException">A row at an index is null; the message names the 0-based index.</exception>
        public static IReadOnlyList<IReadOnlyDictionary<string, string?>> Normalize(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            NormalizationPlan plan)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            List<IReadOnlyDictionary<string, string?>> normalizedRows = new List<IReadOnlyDictionary<string, string?>>(rows.Count);
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                IReadOnlyDictionary<string, string?> row = rows[rowIndex];
                if (row == null)
                {
                    throw new ArgumentException("Row " + rowIndex + " is null.", nameof(rows));
                }

                Dictionary<string, string?> normalized = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, string?> entry in row)
                {
                    normalized[entry.Key] = plan.Normalize(entry.Key, entry.Value);
                }

                normalizedRows.Add(new ReadOnlyDictionary<string, string?>(normalized));
            }

            return normalizedRows.AsReadOnly();
        }
    }
}
