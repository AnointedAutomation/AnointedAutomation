// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/termdict/ (TermDictionary: sorted terms, range by prefix) and Apache Lucene
// lucene/core/src/java/org/apache/lucene/index/TermsEnum.java (seekCeil). Translated from Rust and Java to
// C#: a sorted string array with binary search replaces the FST/sstable, ample for in-memory indexes.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Index
{
    /// <summary>An immutable, ordinally sorted set of terms.</summary>
    public sealed class TermDictionary
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TermDictionary"/> class.
        /// </summary>
        /// <param name="terms">The terms.</param>
        public TermDictionary(IEnumerable<string> terms)
        {
            if (terms == null)
            {
                throw new ArgumentNullException(nameof(terms));
            }
            SortedSet<string> set = new SortedSet<string>(terms, StringComparer.Ordinal);
            string[] array = new string[set.Count];
            set.CopyTo(array);
            Terms = array;
        }

        /// <summary>The number of terms in the dictionary.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Count => Terms.Count;

        /// <summary>Gets the terms.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<string> Terms { get; }

        /// <summary>
        /// Tells whether a term is in the dictionary.
        /// </summary>
        /// <param name="term">The term to look up.</param>
        /// <returns><c>true</c> if the term exists.</returns>
        public bool Contains(string term)
        {
            int i = SeekCeil(term);
            return i < Terms.Count && string.Equals(Terms[i], term, StringComparison.Ordinal);
        }

        /// <summary>The half open index range [lo, hi) of terms starting with <paramref name="prefix"/>.</summary>
        /// <param name="prefix">The prefix the terms must start with.</param>
        /// <param name="lo">Receives the index of the first matching term.</param>
        /// <param name="hi">Receives the index after the last matching term.</param>
        public void PrefixRange(string prefix, out int lo, out int hi)
        {
            if (prefix == null)
            {
                throw new ArgumentNullException(nameof(prefix));
            }
            lo = SeekCeil(prefix);
            hi = lo;
            while (hi < Terms.Count && Terms[hi].StartsWith(prefix, StringComparison.Ordinal))
            {
                hi++;
            }
        }

        /// <summary>Index of the first term &gt;= <paramref name="term"/> (Lucene seekCeil).</summary>
        /// <param name="term">The term to seek.</param>
        /// <returns>The index of that term, or the number of terms when all are smaller.</returns>
        public int SeekCeil(string term)
        {
            int lo = 0;
            int hi = Terms.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (string.CompareOrdinal(Terms[mid], term) < 0) { lo = mid + 1; } else { hi = mid; }
            }
            return lo;
        }
    }
}
