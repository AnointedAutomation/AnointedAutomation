// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/en/EnglishMinimalStemmer.java
// and EnglishMinimalStemFilter.java (Harman's S-stemmer). Translated from Java to C#.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Analysis
{

    /// <summary>Applies <see cref="EnglishMinimalStemmer"/> to every token.</summary>
    public sealed class EnglishMinimalStemFilter : ITokenFilter
    {
        /// <inheritdoc/>
        public List<Token> Apply(List<Token> tokens)
        {
            if (tokens == null)
            {
                throw new ArgumentNullException(nameof(tokens));
            }
            List<Token> output = new List<Token>(tokens.Count);
            foreach (Token token in tokens)
            {
                string stem = EnglishMinimalStemmer.Stem(token.Term);
                output.Add(string.Equals(stem, token.Term, StringComparison.Ordinal) ? token : token.WithTerm(stem));
            }
            return output;
        }
    }
}
