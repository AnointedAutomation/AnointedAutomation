// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/synonym/SynonymGraphFilter.java.
// Translated from Java to C#: greedy longest match of input word sequences over the main path; every
// output phrase is emitted at the match start with type Synonym. A single word output spans the whole
// matched input (positionLength = input words); a multi word output lays its words on consecutive
// positions from the match start. Lucene's side paths for multi word outputs are not reproduced.

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Injects synonyms from a <see cref="SynonymMap"/>, keeping the original tokens.</summary>
    public sealed class SynonymGraphFilter : ITokenFilter
    {
        private readonly SynonymMap _map;

        /// <summary>
        /// Initializes a new instance of the <see cref="SynonymGraphFilter"/> class.
        /// </summary>
        /// <param name="map">The map.</param>
        public SynonymGraphFilter(SynonymMap map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }
            _map = map;
        }

        /// <inheritdoc/>
        public List<Token> Apply(List<Token> tokens)
        {
            ArgumentNullException.ThrowIfNull(tokens);
            if (_map.IsEmpty || tokens.Count == 0)
            {
                return tokens;
            }
            List<Token> units = TokenGraph.FirstAtEachPosition(tokens);
            List<string> words = units.ConvertAll(token => token.Term);
            Dictionary<int, List<Token>> injected = new Dictionary<int, List<Token>>();
            int u = 0;
            while (u < units.Count)
            {
                (int matched, IReadOnlyList<string[]> outputs) = FindLongestMatch(units, words, u);
                if (matched == 0)
                {
                    u++;
                    continue;
                }
                Token first = units[u];
                Token lastUnit = units[u + matched - 1];
                injected[first.Position] = CreateSynonyms(outputs, first, lastUnit, matched);
                u += matched;
            }
            return Merge(tokens, injected);
        }

        /// <summary>Tests whether a run of units sits at consecutive positions.</summary>
        /// <param name="units">One token per position.</param>
        /// <param name="start">The index of the first unit of the run.</param>
        /// <param name="len">The number of units in the run.</param>
        /// <returns><c>true</c> if there is no position gap in the run.</returns>
        private static bool Contiguous(List<Token> units, int start, int len)
        {
            for (int i = 1; i < len; i++)
            {
                if (units[start + i].Position != units[start + i - 1].Position + 1)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Builds the tokens for the synonyms of a matched phrase.</summary>
        /// <param name="outputs">The replacement phrases, each split into words.</param>
        /// <param name="first">The first token of the matched phrase.</param>
        /// <param name="lastUnit">The last token of the matched phrase.</param>
        /// <param name="matched">The number of positions matched.</param>
        /// <returns>The synonym tokens: a single word spans all matched positions, a phrase takes one position per word.</returns>
        private static List<Token> CreateSynonyms(IReadOnlyList<string[]> outputs, Token first, Token lastUnit, int matched)
        {
            List<Token> list = new List<Token>();
            foreach (string[] output in outputs)
            {
                if (output.Length == 1)
                {
                    list.Add(new Token(output[0], first.Position, matched, first.StartOffset, lastUnit.EndOffset, TokenType.Synonym));
                    continue;
                }
                for (int w = 0; w < output.Length; w++)
                {
                    list.Add(new Token(output[w], first.Position + w, 1, first.StartOffset, lastUnit.EndOffset, TokenType.Synonym));
                }
            }
            return list;
        }

        /// <summary>Finds the longest phrase starting at a unit that has synonyms.</summary>
        /// <param name="units">One token per position.</param>
        /// <param name="words">The terms of the units.</param>
        /// <param name="u">The index of the unit to start at.</param>
        /// <returns>The number of units matched and the replacement phrases; a length of 0 when nothing matches.</returns>
        private (int Length, IReadOnlyList<string[]> Outputs) FindLongestMatch(List<Token> units, List<string> words, int u)
        {
            for (int len = Math.Min(_map.MaxInputWords, units.Count - u); len >= 1; len--)
            {
                if (!Contiguous(units, u, len))
                {
                    continue;
                }
                IReadOnlyList<string[]> found = _map.Lookup(words, u, len);
                if (found.Count > 0)
                {
                    return (len, found);
                }
            }
            return (0, Array.Empty<string[]>());
        }

        /// <summary>Inserts the synonym tokens after the original tokens of their start position.</summary>
        /// <param name="tokens">The original tokens.</param>
        /// <param name="injected">The synonym tokens keyed by the position they start at.</param>
        /// <returns>The combined tokens ordered by position.</returns>
        private static List<Token> Merge(List<Token> tokens, Dictionary<int, List<Token>> injected)
        {
            if (injected.Count == 0)
            {
                return tokens;
            }
            List<Token> merged = new List<Token>(tokens.Count + injected.Count * 2);
            for (int i = 0; i < tokens.Count; i++)
            {
                merged.Add(tokens[i]);
                bool lastAtPosition = i + 1 == tokens.Count || tokens[i + 1].Position != tokens[i].Position;
                List<Token>? add;
                if (lastAtPosition && injected.TryGetValue(tokens[i].Position, out add))
                {
                    merged.AddRange(add);
                }
            }
            return merged.OrderBy(x => x.Position).ToList();
        }
    }
}
