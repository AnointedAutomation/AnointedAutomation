// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// One group of records that share the same composite key after normalization.
    /// </summary>
    public sealed class DuplicateGroup
    {
        /// <summary>Gets the normalized key field values that define this group, keyed by field name.</summary>
        public IReadOnlyDictionary<string, string?> Key { get; }

        /// <summary>Gets the records in this group, in the order they were seen.</summary>
        public IReadOnlyList<IReadOnlyDictionary<string, string?>> Records { get; }

        /// <summary>Gets the number of records in this group.</summary>
        public int Count
        {
            get { return Records.Count; }
        }

        /// <summary>Gets whether this group holds duplicates: more than one record with the same key.</summary>
        public bool IsDuplicate
        {
            get { return Count > 1; }
        }

        /// <summary>
        /// Creates a duplicate group.
        /// </summary>
        /// <param name="key">The normalized key field values.</param>
        /// <param name="records">The records in the group.</param>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> or <paramref name="records"/> is null.</exception>
        public DuplicateGroup(IReadOnlyDictionary<string, string?> key, IReadOnlyList<IReadOnlyDictionary<string, string?>> records)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (records == null)
            {
                throw new ArgumentNullException(nameof(records));
            }

            Key = key;
            Records = records;
        }
    }

    /// <summary>
    /// The result of <see cref="DataQualityEngine.FindDuplicates"/>: every group of records that share a composite
    /// key, plus summary counts.
    /// </summary>
    public sealed class DuplicateReport
    {
        /// <summary>Gets every duplicate group, each holding more than one record.</summary>
        public IReadOnlyList<DuplicateGroup> Groups { get; }

        /// <summary>Gets the number of groups that hold duplicates.</summary>
        public int DuplicateGroupCount { get; }

        /// <summary>Gets the total number of records that were examined.</summary>
        public int TotalRecords { get; }

        /// <summary>Gets the total number of records that belong to a duplicate group.</summary>
        public int DuplicateRecords { get; }

        /// <summary>Gets whether any duplicates were found.</summary>
        public bool HasDuplicates
        {
            get { return DuplicateGroupCount > 0; }
        }

        /// <summary>
        /// Creates a report from the duplicate groups.
        /// </summary>
        /// <param name="groups">The groups that hold duplicates.</param>
        /// <param name="totalRecords">The total number of records that were examined.</param>
        /// <exception cref="ArgumentNullException"><paramref name="groups"/> is null.</exception>
    public DuplicateReport(IReadOnlyList<DuplicateGroup> groups, int totalRecords)
    {
        if (groups == null)
        {
            throw new ArgumentNullException(nameof(groups));
        }

        Groups = groups;

        int duplicateGroupCount = 0;
        int duplicateRecords = 0;
        foreach (DuplicateGroup group in groups)
        {
            duplicateGroupCount++;
            duplicateRecords += group.Count;
        }

        DuplicateGroupCount = duplicateGroupCount;
        TotalRecords = totalRecords;
        DuplicateRecords = duplicateRecords;
    }
    }
}
