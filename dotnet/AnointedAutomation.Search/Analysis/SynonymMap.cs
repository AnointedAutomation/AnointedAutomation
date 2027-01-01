// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/synonym/SynonymMap.java
// (SynonymMap.Builder). Translated from Java to C#: the FST of input word sequences became a dictionary
// keyed by the space joined analyzed words, with the longest input length kept for greedy matching.

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Caller supplied synonyms. A group is a set of equivalent phrases (every phrase maps to every
    /// other, Solr "a, b, c" expand=true); a one way rule maps an input to outputs ("a =&gt; b"). Phrases are
    /// analyzed with the analyzer given to <see cref="Build"/>, so they match the indexed form.</summary>
    public sealed class SynonymMap
    {
        private readonly Dictionary<string, List<string[]>> _map;

        /// <summary>Creates a map from analyzed input phrases to their replacements.</summary>
        /// <param name="map">The replacement phrases keyed by the input phrase.</param>
        /// <param name="maxInputWords">The longest input phrase, in words.</param>
        private SynonymMap(Dictionary<string, List<string[]>> map, int maxInputWords)
        {
            _map = map;
            MaxInputWords = maxInputWords;
        }

        /// <summary>An empty map.</summary>
        public static SynonymMap Empty { get; } = new SynonymMap(new Dictionary<string, List<string[]>>(StringComparer.Ordinal), 0);

        /// <summary>Whether the map holds no synonyms.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool IsEmpty => _map.Count == 0;

        /// <summary>The longest input phrase, in words.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int MaxInputWords { get; }

        /// <summary>Builds a map from equivalence groups and one way rules, analyzing every phrase.</summary>
        /// <param name="analyzer">The analyzer applied to every phrase.</param>
        /// <param name="groups">Groups of phrases that are all synonyms of each other.</param>
        /// <param name="oneWay">Rules that rewrite a phrase to other phrases, not the other way round.</param>
        /// <returns>The built map.</returns>
        public static SynonymMap Build(TextAnalyzer analyzer, IEnumerable<IReadOnlyList<string>> groups, IEnumerable<KeyValuePair<string, IReadOnlyList<string>>> oneWay)
        {
            ArgumentNullException.ThrowIfNull(analyzer);
            ArgumentNullException.ThrowIfNull(groups);
            ArgumentNullException.ThrowIfNull(oneWay);
            Dictionary<string, List<string[]>> map = new Dictionary<string, List<string[]>>(StringComparer.Ordinal);
            Dictionary<string, HashSet<string>> seen = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            int maxInput = 0;
            foreach (IReadOnlyList<string> group in groups)
            {
                List<string[]> phrases = AnalyzeGroup(analyzer, group);
                foreach (string[] input in phrases)
                {
                    foreach (string[] output in phrases.Where(output => !ReferenceEquals(input, output)))
                    {
                        maxInput = Math.Max(maxInput, Add(map, seen, input, output));
                    }
                }
            }
            foreach (KeyValuePair<string, IReadOnlyList<string>> rule in oneWay)
            {
                string[] input = Words(analyzer, rule.Key);
                if (input.Length == 0)
                {
                    continue;
                }
                foreach (string phrase in rule.Value)
                {
                    string[] output = Words(analyzer, phrase);
                    if (output.Length > 0)
                    {
                        maxInput = Math.Max(maxInput, Add(map, seen, input, output));
                    }
                }
            }
            return new SynonymMap(map, maxInput);
        }

        /// <summary>The outputs (each a word sequence) for an input word sequence; empty when none.</summary>
        /// <param name="words">The words to read the phrase from.</param>
        /// <param name="start">The index of the first word of the phrase.</param>
        /// <param name="count">The number of words in the phrase.</param>
        /// <returns>The replacement phrases, each split into words; empty when the phrase has no synonyms.</returns>
        public IReadOnlyList<string[]> Lookup(IReadOnlyList<string> words, int start, int count)
        {
            string key = Key(words, start, count);
            List<string[]>? outputs;
            if (_map.TryGetValue(key, out outputs))
            {
                return outputs;
            }
            return Array.Empty<string[]>();
        }

        /// <summary>Records one replacement for an input phrase, skipping identical and repeated pairs.</summary>
        /// <param name="map">The replacement phrases keyed by the input phrase.</param>
        /// <param name="seen">The replacements already recorded for each input phrase.</param>
        /// <param name="input">The words of the phrase to match.</param>
        /// <param name="output">The words of the replacement.</param>
        /// <returns>The number of words in the input, or 0 when input and output are the same phrase.</returns>
        private static int Add(Dictionary<string, List<string[]>> map, Dictionary<string, HashSet<string>> seen, string[] input, string[] output)
        {
            string key = string.Join(" ", input);
            string value = string.Join(" ", output);
            if (string.Equals(key, value, StringComparison.Ordinal))
            {
                return 0;
            }
            HashSet<string>? values;
            if (!seen.TryGetValue(key, out values))
            {
                values = new HashSet<string>(StringComparer.Ordinal);
                seen[key] = values;
                map[key] = new List<string[]>();
            }
            if (values.Add(value))
            {
                map[key].Add(output);
            }
            return input.Length;
        }

        /// <summary>Analyzes every phrase of a synonym group, dropping those that yield no words.</summary>
        /// <param name="analyzer">The analyzer applied to each phrase.</param>
        /// <param name="group">The phrases of the group.</param>
        /// <returns>The analyzed phrases, each split into words.</returns>
        private static List<string[]> AnalyzeGroup(TextAnalyzer analyzer, IReadOnlyList<string> group)
        {
            List<string[]> phrases = new List<string[]>();
            foreach (string phrase in group)
            {
                string[] words = Words(analyzer, phrase);
                if (words.Length > 0)
                {
                    phrases.Add(words);
                }
            }
            return phrases;
        }

        /// <summary>Joins a run of words into the space separated lookup key.</summary>
        /// <param name="words">The words to read from.</param>
        /// <param name="start">The index of the first word.</param>
        /// <param name="count">The number of words.</param>
        /// <returns>The key for the run.</returns>
        private static string Key(IReadOnlyList<string> words, int start, int count)
        {
            if (count == 1)
            {
                return words[start];
            }
            string[] parts = new string[count];
            for (int i = 0; i < count; i++)
            {
                parts[i] = words[start + i];
            }
            return string.Join(" ", parts);
        }

        /// <summary>The main path words of an analyzed phrase (<see cref="TokenGraph.MainPath"/>).</summary>
        /// <param name="analyzer">The analyzer to apply.</param>
        /// <param name="phrase">The phrase to analyze.</param>
        /// <returns>The words on the main path of the analyzed phrase.</returns>
        private static string[] Words(TextAnalyzer analyzer, string phrase)
        {
            return TokenGraph.MainPath(analyzer.Analyze(phrase)).ToArray();
        }
    }
}
