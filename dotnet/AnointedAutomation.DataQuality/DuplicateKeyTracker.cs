// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Streaming duplicate-key detector over composite keys. It applies the same key validation and composite-key rules as
    /// <see cref="DataQualityEngine.FindDuplicates"/> but keeps only bounded accumulator state instead of a row list.
    /// </summary>
    public sealed class DuplicateKeyTracker
    {
        private readonly Dictionary<string, GroupState> groups = new Dictionary<string, GroupState>(StringComparer.Ordinal);
        private readonly IReadOnlyList<string> keyFields;

        /// <summary>Creates a tracker for the given key fields.</summary>
        /// <param name="keyFields">The field names that form the composite duplicate key, in key order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="keyFields"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="keyFields"/> is empty or a key field name is blank.</exception>
        public DuplicateKeyTracker(IReadOnlyList<string> keyFields)
        {
            ArgumentNullException.ThrowIfNull(keyFields);
            DataQualityEngine.ValidateKeyFields(keyFields);
            this.keyFields = keyFields;
        }

        /// <summary>Gets the number of rows with a blank key.</summary>
        public int BlankKeyCount { get; private set; }

        /// <summary>Gets the number of distinct non-blank keys seen so far.</summary>
        public int DistinctKeyCount { get { return groups.Count; } }

        /// <summary>Gets the number of keys that have more than one row.</summary>
        public int DuplicateGroupCount { get; private set; }

        /// <summary>Gets the number of rows that belong to a duplicate group.</summary>
        public int DuplicateRowCount { get; private set; }

        /// <summary>Gets the number of rows added so far.</summary>
        public int TotalRows { get; private set; }

        /// <summary>Adds one row and reports whether its key duplicates an earlier row.</summary>
        /// <param name="row">The row keyed by field name.</param>
        /// <param name="rowTag">Optional caller tag for the row, returned as the first tag of a duplicate group.</param>
        /// <returns>The result for this row.</returns>
        /// <exception cref="ArgumentException"><paramref name="row"/> is null; the message names the row index.</exception>
        public DuplicateKeyAddResult Add(IReadOnlyDictionary<string, string?> row, string? rowTag = null)
        {
            int rowIndex = TotalRows;
            TotalRows++;
            if (row == null)
            {
                throw new ArgumentException("Row " + rowIndex + " is null.", nameof(row));
            }

            string[]? keyValues = DataQualityEngine.ReadKey(row, keyFields);
            if (keyValues == null)
            {
                BlankKeyCount++;
                return new DuplicateKeyAddResult(true, false, false, null);
            }

            string groupKey = DataQualityEngine.JoinKey(keyValues);
            if (!groups.TryGetValue(groupKey, out GroupState? state))
            {
                groups[groupKey] = new GroupState(rowTag);
                return new DuplicateKeyAddResult(false, false, false, null);
            }

            state.Count++;
            if (state.Count == 2)
            {
                DuplicateGroupCount++;
                DuplicateRowCount += 2;
                return new DuplicateKeyAddResult(false, true, true, state.FirstRowTag);
            }

            DuplicateRowCount++;
            return new DuplicateKeyAddResult(false, true, false, state.FirstRowTag);
        }

        private sealed class GroupState
        {
            public GroupState(string? firstRowTag)
            {
                FirstRowTag = firstRowTag;
                Count = 1;
            }

            public int Count { get; set; }
            public string? FirstRowTag { get; }
        }
    }

    /// <summary>Result of adding one row to <see cref="DuplicateKeyTracker"/>.</summary>
    public readonly struct DuplicateKeyAddResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="isBlankKey">True when the row has a blank key.</param>
        /// <param name="isDuplicate">True when the row key matches an earlier row.</param>
        /// <param name="startedDuplicateGroup">True when this row is the second row of a key.</param>
        /// <param name="firstRowTag">Tag of the first row for this key, when supplied.</param>
        public DuplicateKeyAddResult(bool isBlankKey, bool isDuplicate, bool startedDuplicateGroup, string? firstRowTag)
        {
            IsBlankKey = isBlankKey;
            IsDuplicate = isDuplicate;
            StartedDuplicateGroup = startedDuplicateGroup;
            FirstRowTag = firstRowTag;
        }

        /// <summary>Gets the tag of the first row for this key, when supplied.</summary>
        public string? FirstRowTag { get; }

        /// <summary>Gets whether the row has a blank key.</summary>
        public bool IsBlankKey { get; }

        /// <summary>Gets whether the row key matches an earlier row.</summary>
        public bool IsDuplicate { get; }

        /// <summary>Gets whether this row is the second row of a duplicate key group.</summary>
        public bool StartedDuplicateGroup { get; }
    }
}
