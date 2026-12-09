// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// One catalogued virtue: its stable id, its number in the catalogue, its short label, its category, the Greek
    /// (New Testament) and Hebrew (Old Testament) words it is reasoned from, a note, and the Scripture it is grounded
    /// in. Immutable.
    /// </summary>
    public sealed class VirtueEntry
    {
        /// <summary>
        /// Creates a catalogued virtue.
        /// </summary>
        /// <param name="id">Stable id; must be a defined member (so never 0).</param>
        /// <param name="documentNumber">The entry's number in the catalogue.</param>
        /// <param name="name">Short label.</param>
        /// <param name="category">Category; must be a defined member.</param>
        /// <param name="greek">The New Testament Greek word and transliteration.</param>
        /// <param name="hebrew">The Old Testament Hebrew word and transliteration.</param>
        /// <param name="note">How the English label is reasoned from the Greek and Hebrew, or empty.</param>
        /// <param name="references">At least one Scripture reference.</param>
        /// <exception cref="ArgumentException">Thrown when the id or category is not a defined member, or a name, term or reference is missing.</exception>
        public VirtueEntry(VirtueId id, int documentNumber, string name, VirtueCategory category, string greek, string hebrew, string note, params ScriptureReference[] references)
        {
            if (!Enum.IsDefined(typeof(VirtueId), id))
            {
                throw new ArgumentException("The id is not a catalogued VirtueId member.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A catalogued virtue needs a name.", nameof(name));
            }

            if (!Enum.IsDefined(typeof(VirtueCategory), category))
            {
                throw new ArgumentException("A catalogued virtue needs a defined category.", nameof(category));
            }

            if (string.IsNullOrWhiteSpace(greek))
            {
                throw new ArgumentException("A catalogued virtue needs its Greek term.", nameof(greek));
            }

            if (string.IsNullOrWhiteSpace(hebrew))
            {
                throw new ArgumentException("A catalogued virtue needs its Hebrew term.", nameof(hebrew));
            }

            if (references == null || references.Length == 0)
            {
                throw new ArgumentException("A catalogued virtue needs at least one Scripture reference.", nameof(references));
            }

            if (note == null)
            {
                throw new ArgumentNullException(nameof(note));
            }

            Id = id;
            DocumentNumber = documentNumber;
            Name = name;
            Category = category;
            Greek = greek;
            Hebrew = hebrew;
            Note = note;
            References = Array.AsReadOnly((ScriptureReference[])references.Clone());
        }

        /// <summary>Stable id; persist this.</summary>
        public VirtueId Id { get; }

        /// <summary>The entry's number in the catalogue.</summary>
        public int DocumentNumber { get; }

        /// <summary>Short label.</summary>
        public string Name { get; }

        /// <summary>Category.</summary>
        public VirtueCategory Category { get; }

        /// <summary>The New Testament Greek word and transliteration this virtue is reasoned from.</summary>
        public string Greek { get; }

        /// <summary>The Old Testament Hebrew word and transliteration this virtue is reasoned from.</summary>
        public string Hebrew { get; }

        /// <summary>How the NASB English label is reasoned from the Greek and Hebrew, or empty.</summary>
        public string Note { get; }

        /// <summary>The Scripture this virtue is grounded in.</summary>
        public IReadOnlyList<ScriptureReference> References { get; }

        /// <summary>The entry's first Scripture reference, such as "Galatians 5:22-23".</summary>
        public string Scripture
        {
            get
            {
                return References[0].ToString();
            }
        }

        /// <summary>
        /// Returns the label.
        /// </summary>
        /// <returns>The label.</returns>
        public override string ToString()
        {
            return Name;
        }
    }
}
