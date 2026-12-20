// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// One catalogued sin: its stable id, its number in the source checklist, its short label, its
    /// category, the coarse moderation <see cref="Sin"/> it falls under (when one fits), and the
    /// Scripture it is grounded in. Immutable.
    /// </summary>
    public sealed class SinEntry
    {
        /// <summary>
        /// Creates a catalogued sin.
        /// </summary>
        /// <param name="id">Stable id; must be a defined member (so never 0).</param>
        /// <param name="documentNumber">The entry's number in the source checklist.</param>
        /// <param name="name">Short label.</param>
        /// <param name="category">Category; must be a defined member.</param>
        /// <param name="coarseSin">The coarse moderation sin it falls under, or null when none fits.</param>
        /// <param name="note">A note on a source quirk, or empty.</param>
        /// <param name="references">At least one Scripture reference.</param>
        /// <exception cref="ArgumentException">Thrown when the id or category is not a defined member, or the name or references are missing.</exception>
        public SinEntry(SinId id, int documentNumber, string name, SinCategory category, Sin? coarseSin, string note, params ScriptureReference[] references)
            : this(id, documentNumber, name, category, coarseSin, note, false, references)
        {
        }

        private SinEntry(SinId id, int documentNumber, string name, SinCategory? category, Sin? coarseSin, string note, bool omitted, ScriptureReference[] references)
        {
            if (!Enum.IsDefined(typeof(SinId), id))
            {
                throw new ArgumentException("The id is not a catalogued SinId member.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A catalogued sin needs a name.", nameof(name));
            }

            if (!omitted && (!category.HasValue || !Enum.IsDefined(typeof(SinCategory), category.Value)))
            {
                throw new ArgumentException("A catalogued sin needs a defined category.", nameof(category));
            }

            if (references == null || (!omitted && references.Length == 0))
            {
                throw new ArgumentException("A catalogued sin needs at least one Scripture reference.", nameof(references));
            }

            if (note == null)
            {
                throw new ArgumentNullException(nameof(note));
            }

            Id = id;
            DocumentNumber = documentNumber;
            Name = name;
            Category = category;
            CoarseSin = coarseSin;
            Note = note;
            IsOmitted = omitted;
            References = Array.AsReadOnly((ScriptureReference[])references.Clone());
        }

        /// <summary>Category; null only for an omitted placeholder.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public SinCategory? Category { get; }

        /// <summary>The coarse moderation sin it falls under, or null when none fits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public Sin? CoarseSin { get; }

        /// <summary>The entry's number in the source checklist (two entries share 566).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int DocumentNumber { get; }

        /// <summary>Stable id; persist this.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public SinId Id { get; }

        /// <summary>True for a placeholder of a number the source skips.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool IsOmitted { get; }

        /// <summary>Short label.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Name { get; }

        /// <summary>A note on a source quirk, or empty.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string Note { get; }

        /// <summary>
        /// The virtues that oppose this sin: a closer set when the catalog names one for this id,
        /// otherwise the defaults for its <see cref="SinCategory"/>. Added in 4.1.0.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public IReadOnlyList<VirtueEntry> OpposingVirtues => SinVirtueMap.For(this);

        /// <summary>The Scripture this sin is grounded in (empty only when omitted).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public IReadOnlyList<ScriptureReference> References { get; }

        /// <summary>The category of a witnessable (non-omitted) entry.</summary>
        /// <exception cref="InvalidOperationException">Thrown for an omitted placeholder, which has no category.</exception>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public SinCategory RequiredCategory
        {
            get
            {
                return Category ?? throw new InvalidOperationException("Sin " + Id + " is an omitted placeholder and has no category.");
            }
        }

        /// <summary>
        /// Creates the placeholder for a number the source checklist skips.
        /// </summary>
        /// <param name="id">Stable id.</param>
        /// <param name="documentNumber">The skipped number.</param>
        /// <param name="note">Why it is a placeholder.</param>
        /// <returns>An omitted entry with a null category, coarse sin or references.</returns>
        public static SinEntry Omitted(SinId id, int documentNumber, string note) =>
            new SinEntry(id, documentNumber, "(omitted)", null, null, note, true, new ScriptureReference[0]);

        /// <summary>
        /// Returns the label.
        /// </summary>
        /// <returns>The label.</returns>
        public override string ToString() => Name;
    }
}
