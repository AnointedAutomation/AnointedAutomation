// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// The result of <see cref="DataQualityEngine.FindDuplicates"/>: every group of two or more rows that share a
    /// composite key, the rows with a blank key, and the summary counts.
    /// </summary>
    public sealed class DuplicateReport
    {
        /// <summary>
        /// Creates a report.
        /// </summary>
        /// <param name="groups">The groups that hold duplicates.</param>
        /// <param name="blankKeyRows">The 0-based indexes of rows with a blank key.</param>
        /// <param name="totalRows">The total number of rows examined.</param>
        /// <param name="distinctKeyCount">The number of distinct non-blank composite keys.</param>
        /// <exception cref="ArgumentNullException"><paramref name="groups"/> or <paramref name="blankKeyRows"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="totalRows"/> or <paramref name="distinctKeyCount"/> is negative.</exception>
        public DuplicateReport(
            IReadOnlyList<DuplicateGroup> groups,
            IReadOnlyList<int> blankKeyRows,
            int totalRows,
            int distinctKeyCount)
        {
            if (groups == null)
            {
                throw new ArgumentNullException(nameof(groups));
            }

            if (blankKeyRows == null)
            {
                throw new ArgumentNullException(nameof(blankKeyRows));
            }

            if (totalRows < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalRows), "The total row count must not be negative.");
            }

            if (distinctKeyCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(distinctKeyCount), "The distinct key count must not be negative.");
            }

            List<DuplicateGroup> copiedGroups = new List<DuplicateGroup>(groups.Count);
            for (int index = 0; index < groups.Count; index++)
            {
                DuplicateGroup group = groups[index];
                if (group == null)
                {
                    throw new ArgumentException("The duplicate groups contain a null group.", nameof(groups));
                }

                copiedGroups.Add(group);
            }

            List<int> copiedBlankRows = new List<int>(blankKeyRows.Count);
            for (int index = 0; index < blankKeyRows.Count; index++)
            {
                int row = blankKeyRows[index];
                if (row < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(blankKeyRows), "A blank-key row must not be negative.");
                }

                copiedBlankRows.Add(row);
            }

            Groups = copiedGroups.AsReadOnly();
            BlankKeyRows = copiedBlankRows.AsReadOnly();
            TotalRows = totalRows;
            DistinctKeyCount = distinctKeyCount;
        }

        /// <summary>Gets the 0-based indexes of rows excluded because a key field was blank, in input order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<int> BlankKeyRows { get; }

        /// <summary>Gets the number of distinct composite keys among rows without a blank key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int DistinctKeyCount { get; }

        /// <summary>Gets the number of groups that hold duplicates.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int DuplicateGroupCount
        {
            get { return Groups.Count; }
        }

        /// <summary>Gets every duplicate group, each holding two or more rows.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<DuplicateGroup> Groups { get; }

        /// <summary>Gets whether any duplicates were found.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool HasDuplicates
        {
            get { return Groups.Count > 0; }
        }

        /// <summary>Gets the total number of rows that were examined, including blank-key rows.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int TotalRows { get; }
    }
}
