// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/analysis/Analyzer.java and
// CustomAnalyzer, and tantivy src/tokenizer/tokenizer.rs (TextAnalyzer and its builder). Translated from Java
// and Rust to C#.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>A tokenizer followed by a chain of filters. Immutable and thread safe when its parts are.</summary>
    public sealed class TextAnalyzer
    {
        private readonly ITokenFilter[] _filters;
        private readonly ITokenizer _tokenizer;

        /// <summary>
        /// Initializes a new instance of the <see cref="TextAnalyzer"/> class.
        /// </summary>
        /// <param name="tokenizer">The tokenizer.</param>
        /// <param name="filters">The filters.</param>
        public TextAnalyzer(ITokenizer tokenizer, IReadOnlyList<ITokenFilter> filters)
        {
            if (tokenizer == null)
            {
                throw new ArgumentNullException(nameof(tokenizer));
            }
            if (filters == null)
            {
                throw new ArgumentNullException(nameof(filters));
            }
            _tokenizer = tokenizer;
            _filters = new ITokenFilter[filters.Count];
            for (int i = 0; i < filters.Count; i++)
            {
                if (filters[i] == null)
                {
                    throw new ArgumentException("Filter " + i + " is null.", nameof(filters));
                }
                _filters[i] = filters[i];
            }
        }

        /// <summary>The analyzed tokens of <paramref name="text"/>; empty for null or blank text.</summary>
        /// <param name="text">The text to analyze.</param>
        /// <returns>The tokens left after tokenizing and running every filter in order.</returns>
        public List<Token> Analyze(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return new List<Token>();
            }
            List<Token> tokens = _tokenizer.Tokenize(text);
            for (int i = 0; i < _filters.Length; i++)
            {
                tokens = _filters[i].Apply(tokens);
            }
            return tokens;
        }
    }
}
