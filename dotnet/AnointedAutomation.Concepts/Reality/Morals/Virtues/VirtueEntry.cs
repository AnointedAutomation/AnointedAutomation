// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// One catalogued virtue: its stable id, short label, category, the original-language terms
    /// that name it (for the fruit of the Spirit), a note (including Orthodox and deuterocanonical
    /// parallels), and the Scripture it is grounded in. Immutable.
    /// </summary>
    public sealed class VirtueEntry
    {
        /// <summary>
        /// Creates a catalogued virtue.
        /// </summary>
        /// <param name="id">Stable id; must be a defined member (so never 0).</param>
        /// <param name="name">Short label.</param>
        /// <param name="category">Category; must be a defined member.</param>
        /// <param name="greekTerm">The Greek term, with its transliteration, or empty when not applicable.</param>
        /// <param name="hebrewTerm">The Hebrew term, with its transliteration, or empty when not applicable.</param>
        /// <param name="note">A note, such as an Orthodox or deuterocanonical parallel, or empty.</param>
        /// <param name="references">At least one Scripture reference.</param>
        /// <exception cref="ArgumentException">Thrown when the id or category is not a defined member, or the name or references are missing.</exception>
        /// <exception cref="ArgumentNullException">Thrown when the Greek term, Hebrew term or note is null.</exception>
        public VirtueEntry(VirtueId id, string name, VirtueCategory category, string greekTerm, string hebrewTerm, string note, params ScriptureReference[] references)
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

            if (ReferenceEquals(references, null) || references.Length == 0)
            {
                throw new ArgumentException("A catalogued virtue needs at least one Scripture reference.", nameof(references));
            }

            if (ReferenceEquals(greekTerm, null))
            {
                throw new ArgumentNullException(nameof(greekTerm));
            }

            if (ReferenceEquals(hebrewTerm, null))
            {
                throw new ArgumentNullException(nameof(hebrewTerm));
            }

            if (ReferenceEquals(note, null))
            {
                throw new ArgumentNullException(nameof(note));
            }

            Id = id;
            Name = name;
            Category = category;
            GreekTerm = greekTerm;
            HebrewTerm = hebrewTerm;
            Note = note;
            References = Array.AsReadOnly((ScriptureReference[])references.Clone());
        }

        /// <summary>Stable id; persist this.</summary>
        public VirtueId Id { get; }

        /// <summary>Short label.</summary>
        public string Name { get; }

        /// <summary>The category.</summary>
        public VirtueCategory Category { get; }

        /// <summary>The Greek term with its transliteration, or empty when not applicable.</summary>
        public string GreekTerm { get; }

        /// <summary>The Hebrew term with its transliteration, or empty when not applicable.</summary>
        public string HebrewTerm { get; }

        /// <summary>A note, such as an Orthodox or deuterocanonical parallel, or empty.</summary>
        public string Note { get; }

        /// <summary>The Scripture this virtue is grounded in.</summary>
        public IReadOnlyList<ScriptureReference> References { get; }

        /// <summary>
        /// Returns the label.
        /// </summary>
        /// <returns>The label.</returns>
        public override string ToString() => Name;
    }
}
