// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// One group of rows that share the same composite key values.
    /// </summary>
    public sealed class DuplicateGroup
    {
        /// <summary>
        /// Creates a duplicate group.
        /// </summary>
        /// <param name="keyValues">The key values, in key field order.</param>
        /// <param name="rows">The 0-based row indexes in the group.</param>
        /// <exception cref="ArgumentNullException"><paramref name="keyValues"/> or <paramref name="rows"/> is null.</exception>
        public DuplicateGroup(IReadOnlyList<string> keyValues, IReadOnlyList<int> rows)
        {
            if (keyValues == null)
            {
                throw new ArgumentNullException(nameof(keyValues));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            List<string> copiedKeys = new List<string>(keyValues.Count);
            for (int index = 0; index < keyValues.Count; index++)
            {
                string? keyValue = keyValues[index];
                if (keyValue == null)
                {
                    throw new ArgumentException("A key value must not be null.", nameof(keyValues));
                }

                copiedKeys.Add(keyValue);
            }

            List<int> copiedRows = new List<int>(rows.Count);
            for (int index = 0; index < rows.Count; index++)
            {
                int row = rows[index];
                if (row < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(rows), "A group row must not be negative.");
                }

                copiedRows.Add(row);
            }

            KeyValues = copiedKeys.AsReadOnly();
            Rows = copiedRows.AsReadOnly();
        }

        /// <summary>Gets the number of rows in this group.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int Count
        {
            get { return Rows.Count; }
        }

        /// <summary>Gets whether this group holds duplicates: more than one row with the same key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool IsDuplicate
        {
            get { return Rows.Count > 1; }
        }

        /// <summary>Gets the key values that define this group, in key field order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<string> KeyValues { get; }

        /// <summary>Gets the 0-based row indexes in this group, in input order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<int> Rows { get; }
    }
}
