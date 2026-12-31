// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/shingle/ShingleFilter.java.
// Translated from Java to C#: shingles are built over consecutive positions of the token list (the first
// token at each position), joined by the separator, spanning their positions. Filler tokens for position
// holes are not ported: a hole ends the shingle, as with Lucene's empty filler token.

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Emits word n-grams ("shingles") such as "pot holder" from "pot", "holder".</summary>
    public sealed class ShingleFilter : ITokenFilter
    {
        /// <summary>Lucene's ShingleFilter.DEFAULT_TOKEN_SEPARATOR.</summary>
        public const string DefaultSeparator = " ";
        private readonly int _maxShingleSize;

        private readonly int _minShingleSize;
        private readonly bool _outputUnigrams;
        private readonly string _separator;

        /// <summary>
        /// Initializes a new instance of the <see cref="ShingleFilter"/> class.
        /// </summary>
        /// <param name="minShingleSize">The min shingle size.</param>
        /// <param name="maxShingleSize">The max shingle size.</param>
        /// <param name="outputUnigrams">The output unigrams.</param>
        /// <param name="separator">The separator.</param>
        public ShingleFilter(int minShingleSize, int maxShingleSize, bool outputUnigrams, string separator)
        {
            if (minShingleSize < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(minShingleSize), "Minimum shingle size must be >= 2.");
            }
            if (maxShingleSize < minShingleSize)
            {
                throw new ArgumentOutOfRangeException(nameof(maxShingleSize), "Maximum shingle size must be >= minimum.");
            }
            if (separator == null)
            {
                throw new ArgumentNullException(nameof(separator));
            }
            _minShingleSize = minShingleSize;
            _maxShingleSize = maxShingleSize;
            _outputUnigrams = outputUnigrams;
            _separator = separator;
        }

        /// <inheritdoc/>
        public List<Token> Apply(List<Token> tokens)
        {
            ArgumentNullException.ThrowIfNull(tokens);
            // The first token at each position is the shingle unit (Lucene shingles the main path).
            List<Token> units = TokenGraph.FirstAtEachPosition(tokens);
            List<Token> output = new List<Token>(tokens.Count * 2);
            int next = 0;
            for (int u = 0; u < units.Count; u++)
            {
                Token head = units[u];
                if (_outputUnigrams)
                {
                    while (next < tokens.Count && tokens[next].Position == head.Position)
                    {
                        output.Add(tokens[next]);
                        next++;
                    }
                }
                AppendShingles(units, u, output);
            }
            return output;
        }

        /// <summary>Adds the shingles that start at one unit, stopping at the first gap in positions.</summary>
        /// <param name="units">One token per position.</param>
        /// <param name="u">The index of the unit the shingles start at.</param>
        /// <param name="output">The token list the shingles are appended to.</param>
        private void AppendShingles(List<Token> units, int u, List<Token> output)
        {
            Token head = units[u];
            StringBuilder sb = new StringBuilder(head.Term);
            int expected = head.Position + 1;
            for (int size = 2; size <= _maxShingleSize && u + size - 1 < units.Count; size++)
            {
                Token tail = units[u + size - 1];
                if (tail.Position != expected)
                {
                    break;
                }
                sb.Append(_separator).Append(tail.Term);
                expected++;
                if (size >= _minShingleSize)
                {
                    output.Add(new Token(sb.ToString(), head.Position, size, head.StartOffset, tail.EndOffset, TokenType.Shingle));
                }
            }
        }
    }
}
