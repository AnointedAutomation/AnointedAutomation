// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/search/ (BooleanClause.Occur, TermQuery,
// PhraseQuery, FuzzyQuery) and tantivy src/query/ (Occur, TermQuery, PhraseQuery, FuzzyTermQuery).
// Translated from Java and Rust to C# as a small typed query model.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Query
{
    /// <summary>How a clause takes part in matching. Zero is reserved.</summary>
    public enum Occur
    {
        /// <summary>The occurrence is not set.</summary>
        Unknown = 0,
        /// <summary>Required; scores.</summary>
        Must = 1,
        /// <summary>Optional; scores when it matches. With no Must clause at least one Should must match.</summary>
        Should = 2,
        /// <summary>Excludes matching documents.</summary>
        MustNot = 3,
    }

    /// <summary>A typed query clause.</summary>
    public abstract class QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="QueryClause"/> class.
        /// </summary>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        protected QueryClause(Occur occur, IReadOnlyList<string>? fields)
        {
            if (occur == Occur.Unknown)
            {
                throw new ArgumentException("Occur is required.", nameof(occur));
            }
            Occur = occur;
            Fields = fields;
        }

        /// <summary>Text fields to search; null searches every text field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string>? Fields { get; }

        /// <summary>How this clause takes part in matching.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public Occur Occur { get; }
    }

    /// <summary>Every analyzed word of <see cref="Text"/> must match (a BooleanQuery of MUST TermQuery).</summary>
    public sealed class TermClause : QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TermClause"/> class.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        public TermClause(string text, Occur occur, IReadOnlyList<string>? fields)
            : base(occur, fields)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Text is required.", nameof(text));
            }
            Text = text;
        }

        /// <summary>The term text to match.</summary>
        public string Text { get; }
    }

    /// <summary>The analyzed words of <see cref="Text"/> in order, each within <see cref="Slop"/> extra
    /// positions of the previous, in one positions enabled field.</summary>
    public sealed class PhraseClause : QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PhraseClause"/> class.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="slop">The slop.</param>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        public PhraseClause(string text, int slop, Occur occur, IReadOnlyList<string>? fields)
            : base(occur, fields)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Text is required.", nameof(text));
            }
            if (slop < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slop));
            }
            Text = text;
            Slop = slop;
        }

        /// <summary>How many positions the phrase terms may be apart.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public int Slop { get; }
        /// <summary>The phrase text to match.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Text { get; }
    }

    /// <summary>Terms within <see cref="MaxEdits"/> of <see cref="Term"/> (Levenshtein automaton).</summary>
    public sealed class FuzzyClause : QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FuzzyClause"/> class.
        /// </summary>
        /// <param name="term">The term.</param>
        /// <param name="maxEdits">The max edits.</param>
        /// <param name="transpositions">The transpositions.</param>
        /// <param name="prefixLength">The prefix length.</param>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        public FuzzyClause(string term, int maxEdits, bool transpositions, int prefixLength, Occur occur, IReadOnlyList<string>? fields)
            : base(occur, fields)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                throw new ArgumentException("Term is required.", nameof(term));
            }
            if (maxEdits < 0 || maxEdits > Fuzzy.LevenshteinAutomatonBuilder.MaximumSupportedDistance)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEdits));
            }
            if (prefixLength < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(prefixLength));
            }
            Term = term;
            MaxEdits = maxEdits;
            Transpositions = transpositions;
            PrefixLength = prefixLength;
        }

        /// <summary>The largest edit distance a match may have.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public int MaxEdits { get; }
        /// <summary>How many leading characters must match exactly.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public int PrefixLength { get; }
        /// <summary>The term to match approximately.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Term { get; }
        /// <summary>Whether swapping two adjacent characters counts as one edit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public bool Transpositions { get; }
    }
}
