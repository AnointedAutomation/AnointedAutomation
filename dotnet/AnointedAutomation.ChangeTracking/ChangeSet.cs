// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ChangeTracking
{
    /// <summary>
    /// One recorded change set: the sequence number, the capture time and the ordered changes.
    /// </summary>
    public sealed class ChangeSet
    {
        /// <summary>
        /// Creates one change set.
        /// </summary>
        /// <param name="sequence">The sequence number, one or greater.</param>
        /// <param name="capturedAt">The time the change set was captured.</param>
        /// <param name="changes">The ordered changes.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="sequence"/> is less than one.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="changes"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="changes"/> contains a null entry.</exception>
        public ChangeSet(long sequence, DateTimeOffset capturedAt, IReadOnlyList<ChangeEntry> changes)
        {
            if (sequence < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(sequence),
                    sequence,
                    "The change set sequence must be one or greater, but it is " + sequence + ".");
            }

            if (changes == null)
            {
                throw new ArgumentNullException(nameof(changes));
            }

            List<ChangeEntry> copy = new List<ChangeEntry>(changes.Count);
            for (int i = 0; i < changes.Count; i++)
            {
                ChangeEntry entry = changes[i];
                if (entry == null)
                {
                    throw new ArgumentException("The changes list contains a null entry at index " + i + ".", nameof(changes));
                }

                copy.Add(entry);
            }

            Sequence = sequence;
            CapturedAt = capturedAt;
            Changes = copy.AsReadOnly();
        }

        /// <summary>Gets the time the change set was captured.</summary>
        public DateTimeOffset CapturedAt { get; }

        /// <summary>Gets the ordered changes in this change set.</summary>
        public IReadOnlyList<ChangeEntry> Changes { get; }

        /// <summary>Gets the sequence number, starting at one.</summary>
        public long Sequence { get; }
    }
}
