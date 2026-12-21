// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds person names with three signals, strongest first: a name the caller listed in the gazetteer
    /// (<c>pii.name.gazetteer</c>, confidence 0.95), a name after a title or a role cue such as <c>Dr</c>,
    /// <c>Pastor</c> or <c>Rev</c> (<c>pii.name</c>, 0.80), and a bare capitalised sequence of two or three tokens
    /// that does not start a sentence (<c>pii.name</c>, 0.50). The gazetteer is the accurate signal: a list of the
    /// organization's own members or staff finds those people in any case and in any sentence, and nothing else.
    /// <para>
    /// Precision is limited on purpose. The rules are English-centric, a capitalised sequence is also a book, a
    /// building or a heading, and a name in lower case is not found by the sequence pass. The detector prefers a false
    /// positive to a missed name, because a masked ordinary word is a small cost and a name sent to a model is not.
    /// Every match carries a confidence, so a caller can drop the weaker ones, and the policy's <c>MinConfidence</c>
    /// setting does the same for a whole guard.
    /// </para>
    /// </summary>
    public sealed class NameDetector : IDetector
    {
        /// <summary>The confidence of a name after a title or a role cue.</summary>
        private const double CueConfidence = 0.80;

        /// <summary>The confidence of a name the caller listed in the gazetteer.</summary>
        private const double GazetteerConfidence = 0.95;

        /// <summary>The confidence of a bare capitalised sequence of two or three tokens.</summary>
        private const double SequenceConfidence = 0.50;

        /// <summary>The titles and roles that introduce a name.</summary>
        private static readonly string[] Cues =
        {
            "Mr", "Mrs", "Ms", "Mx", "Dr", "Rev", "Pastor", "Father", "Sister", "Brother",
            "Elder", "Deacon", "Bishop", "Prof"
        };

        /// <summary>
        /// The words that end a capitalised sequence and never count as a name: the days, the months, common articles
        /// and pronouns, the names of God and Christ, the words of a church and a street, and the US states.
        /// </summary>
        private static readonly HashSet<string> StopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "The", "A", "An", "I", "God", "Jesus", "Christ", "Lord", "Church", "Street", "Avenue",
            "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday",
            "January", "February", "March", "April", "May", "June", "July", "August", "September", "October",
            "November", "December",
            "Alabama", "Alaska", "Arizona", "Arkansas", "California", "Colorado", "Connecticut", "Delaware",
            "Florida", "Georgia", "Hawaii", "Idaho", "Illinois", "Indiana", "Iowa", "Kansas", "Kentucky",
            "Louisiana", "Maine", "Maryland", "Massachusetts", "Michigan", "Minnesota", "Mississippi", "Missouri",
            "Montana", "Nebraska", "Nevada", "New Hampshire", "New Jersey", "New Mexico", "New York",
            "North Carolina", "North Dakota", "Ohio", "Oklahoma", "Oregon", "Pennsylvania", "Rhode Island",
            "South Carolina", "South Dakota", "Tennessee", "Texas", "Utah", "Vermont", "Virginia", "Washington",
            "West Virginia", "Wisconsin", "Wyoming"
        };

        /// <summary>Whether a bare capitalised sequence of two or three tokens is reported.</summary>
        private readonly bool _detectCapitalisedSequences;

        /// <summary>Whether a name after a title or a role cue is reported.</summary>
        private readonly bool _detectCueNames;

        /// <summary>The gazetteer entries as token sequences, the longest first.</summary>
        private readonly List<string[]> _gazetteer;

        /// <summary>
        /// Creates the detector.
        /// </summary>
        /// <param name="gazetteer">
        /// The names to find, for example <c>Mary Okafor</c>. Matching is case-insensitive and on whole tokens, and an
        /// entry with extra spaces is normalised. Not null; may be empty, which leaves the cue and sequence passes.
        /// No entry may be blank. The library never ships a list of real people.
        /// </param>
        /// <param name="detectCueNames">Whether to report a name that follows a title or a role cue.</param>
        /// <param name="detectCapitalisedSequences">Whether to report a bare capitalised sequence of two or three tokens.</param>
        /// <exception cref="ArgumentNullException"><paramref name="gazetteer"/> is null.</exception>
        /// <exception cref="ArgumentException">An entry of <paramref name="gazetteer"/> is empty or whitespace.</exception>
        public NameDetector(IEnumerable<string> gazetteer, bool detectCueNames, bool detectCapitalisedSequences)
        {
            if (gazetteer == null)
            {
                throw new ArgumentNullException(nameof(gazetteer));
            }

            List<string[]> entries = new List<string[]>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int index = 0;
            foreach (string entry in gazetteer)
            {
                if (string.IsNullOrWhiteSpace(entry))
                {
                    throw new ArgumentException(
                        "The gazetteer entry at index " + index + " is blank; give a name or leave the entry out.",
                        nameof(gazetteer));
                }

                string[] tokens = Normalize(entry);
                string key = string.Join(" ", tokens);
                if (seen.Add(key))
                {
                    entries.Add(tokens);
                }

                index++;
            }

            entries.Sort(CompareGazetteerEntries);
            _gazetteer = entries;
            _detectCueNames = detectCueNames;
            _detectCapitalisedSequences = detectCapitalisedSequences;
        }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.PersonName; } }

        /// <summary>The stable detector id; a gazetteer match reports <see cref="DetectorIds.NameGazetteer"/> instead.</summary>
        public string Id { get { return DetectorIds.Name; } }

        /// <summary>
        /// Finds the names in the prompt. A gazetteer match wins over the cue and sequence passes, and a span reported
        /// by one pass is not reported again by a later one.
        /// </summary>
        /// <param name="text">The prompt. Not null; a blank prompt gives no match.</param>
        /// <returns>One match per name, ordered by start, and by length descending at the same start.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<Detection> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<Token> tokens = Tokenize(text);
            bool[] covered = new bool[tokens.Count];
            List<Detection> matches = new List<Detection>();

            if (_gazetteer.Count > 0)
            {
                CollectGazetteer(text, tokens, covered, matches);
            }

            if (_detectCueNames)
            {
                CollectCues(text, tokens, covered, matches);
            }

            if (_detectCapitalisedSequences)
            {
                CollectCapitalisedSequences(text, tokens, covered, matches);
            }

            matches.Sort(CompareMatches);
            return matches.AsReadOnly();
        }

        /// <summary>Reports a bare capitalised sequence of two or three tokens that does not start a sentence.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="tokens">The tokens of the prompt.</param>
        /// <param name="covered">The tokens a match already covers; this pass marks what it finds.</param>
        /// <param name="matches">The match list to add to.</param>
        private void CollectCapitalisedSequences(string text, List<Token> tokens, bool[] covered, List<Detection> matches)
        {
            int index = 0;
            while (index < tokens.Count)
            {
                if (!IsCapitalisedNameToken(tokens, covered, index))
                {
                    index++;
                    continue;
                }

                int startIndex = index;
                int endIndex = FindSequenceEnd(tokens, covered, startIndex);
                int count = endIndex - startIndex + 1;
                if (count >= 2 && count <= 3 && !StartsSentence(text, tokens[startIndex].start))
                {
                    int start = tokens[startIndex].start;
                    int end = tokens[endIndex].end;
                    matches.Add(new Detection(
                        DetectorIds.Name,
                        category,
                        start,
                        end - start,
                        text.Substring(start, end - start),
                        SequenceConfidence));
                    MarkCovered(covered, startIndex, endIndex);
                }

                index = endIndex + 1;
            }
        }

        /// <summary>Reports a name of one to three capitalised tokens after a title or a role cue.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="tokens">The tokens of the prompt.</param>
        /// <param name="covered">The tokens a match already covers; this pass marks what it finds.</param>
        /// <param name="matches">The match list to add to.</param>
        private void CollectCues(string text, List<Token> tokens, bool[] covered, List<Detection> matches)
        {
            int index = 0;
            while (index < tokens.Count)
            {
                if (covered[index] || !IsCue(tokens[index].Text))
                {
                    index++;
                    continue;
                }

                int endIndex = FindCueEnd(tokens, covered, index + 1);
                if (endIndex == index + 1)
                {
                    index++;
                    continue;
                }

                int start = tokens[index + 1].start;
                int end = tokens[endIndex - 1].end;
                matches.Add(new Detection(
                    DetectorIds.Name,
                    category,
                    start,
                    end - start,
                    text.Substring(start, end - start),
                    CueConfidence));
                MarkCovered(covered, index, endIndex - 1);
                index = endIndex;
            }
        }

        /// <summary>Reports every gazetteer entry in the prompt, the longest entry first at each token.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="tokens">The tokens of the prompt.</param>
        /// <param name="covered">The tokens a match already covers; this pass marks what it finds.</param>
        /// <param name="matches">The match list to add to.</param>
        private void CollectGazetteer(string text, List<Token> tokens, bool[] covered, List<Detection> matches)
        {
            int index = 0;
            while (index < tokens.Count)
            {
                bool found = false;
                for (int entryIndex = 0; entryIndex < _gazetteer.Count; entryIndex++)
                {
                    string[] entry = _gazetteer[entryIndex];
                    if (index + entry.Length > tokens.Count)
                    {
                        continue;
                    }

                    if (!MatchesAt(tokens, index, entry))
                    {
                        continue;
                    }

                    int start = tokens[index].start;
                    int end = tokens[index + entry.Length - 1].end;
                    matches.Add(new Detection(
                        DetectorIds.NameGazetteer,
                        category,
                        start,
                        end - start,
                        text.Substring(start, end - start),
                        GazetteerConfidence));
                    for (int tokenIndex = index; tokenIndex < index + entry.Length; tokenIndex++)
                    {
                        covered[tokenIndex] = true;
                    }

                    index = index + entry.Length;
                    found = true;
                    break;
                }

                if (!found)
                {
                    index++;
                }
            }
        }

        /// <summary>Orders the gazetteer entries by their token count, the longest first, and by ordinal text at a tie.</summary>
        /// <param name="left">The first entry.</param>
        /// <param name="right">The second entry.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareGazetteerEntries(string[] left, string[] right)
        {
            int result = right.Length.CompareTo(left.Length);
            if (result != 0)
            {
                return result;
            }

            return string.CompareOrdinal(string.Join(" ", left), string.Join(" ", right));
        }

        /// <summary>Orders the matches by their start, and by length descending at the same start.</summary>
        /// <param name="left">The first match.</param>
        /// <param name="right">The second match.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareMatches(Detection left, Detection right)
        {
            int result = left.start.CompareTo(right.start);
            if (result != 0)
            {
                return result;
            }

            return right.length.CompareTo(left.length);
        }

        private static int FindCueEnd(List<Token> tokens, bool[] covered, int start)
        {
            int endIndex = start;
            while (endIndex < tokens.Count && endIndex - start < 3)
            {
                Token token = tokens[endIndex];
                if (covered[endIndex] || !char.IsUpper(token.Text[0]) || IsStopWord(token.Text))
                {
                    break;
                }

                endIndex++;
            }

            return endIndex;
        }

        private static int FindSequenceEnd(List<Token> tokens, bool[] covered, int start)
        {
            int endIndex = start;
            while (endIndex + 1 < tokens.Count && IsCapitalisedNameToken(tokens, covered, endIndex + 1))
            {
                endIndex++;
            }

            return endIndex;
        }

        private static bool IsCapitalisedNameToken(List<Token> tokens, bool[] covered, int index)
        {
            return !covered[index]
                && char.IsUpper(tokens[index].Text[0])
                && !IsStopWord(tokens[index].Text);
        }

        /// <summary>Tells whether a token is a title or a role cue, without a difference in case.</summary>
        /// <param name="value">The token text.</param>
        /// <returns>True for a cue word.</returns>
        private static bool IsCue(string value)
        {
            for (int index = 0; index < Cues.Length; index++)
            {
                if (string.Equals(Cues[index], value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether a character continues a name token.</summary>
        /// <param name="value">The character.</param>
        /// <returns>True for a letter, an apostrophe or a hyphen.</returns>
        private static bool IsNameChar(char value)
        {
            return char.IsLetter(value) || value == '\'' || value == '-';
        }

        /// <summary>Tells whether a token is a stop word, without a difference in case.</summary>
        /// <param name="value">The token text.</param>
        /// <returns>True for a stop word.</returns>
        private static bool IsStopWord(string value)
        {
            return StopWords.Contains(value);
        }

        private static void MarkCovered(bool[] covered, int start, int end)
        {
            for (int tokenIndex = start; tokenIndex <= end; tokenIndex++)
            {
                covered[tokenIndex] = true;
            }
        }

        /// <summary>Tells whether the tokens at an offset equal a gazetteer entry, without a difference in case.</summary>
        /// <param name="tokens">The tokens of the prompt.</param>
        /// <param name="start">The offset of the first token.</param>
        /// <param name="entry">The gazetteer entry.</param>
        /// <returns>True when every token matches in order.</returns>
        private static bool MatchesAt(List<Token> tokens, int start, string[] entry)
        {
            for (int index = 0; index < entry.Length; index++)
            {
                if (!string.Equals(tokens[start + index].Text, entry[index], StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Splits a gazetteer entry into upper-case words, with any run of whitespace as the separator.</summary>
        /// <param name="entry">The entry.</param>
        /// <returns>The words of the entry.</returns>
        private static string[] Normalize(string entry)
        {
            List<string> words = new List<string>();
            int index = 0;
            while (index < entry.Length)
            {
                if (char.IsWhiteSpace(entry[index]))
                {
                    index++;
                    continue;
                }

                int start = index;
                while (index < entry.Length && !char.IsWhiteSpace(entry[index]))
                {
                    index++;
                }

                words.Add(entry.Substring(start, index - start).ToUpperInvariant());
            }

            return words.ToArray();
        }

        /// <summary>Tells whether a token begins a sentence: the first token, or one after a full stop, a question, an exclamation or a line break.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="start">The offset of the token.</param>
        /// <returns>True when no word comes before the token in its sentence.</returns>
        private static bool StartsSentence(string text, int start)
        {
            int index = start - 1;
            while (index >= 0 && (text[index] == ' ' || text[index] == '\t' || text[index] == '\r'))
            {
                index--;
            }

            if (index < 0)
            {
                return true;
            }

            char previous = text[index];
            return previous == '.' || previous == '!' || previous == '?' || previous == '\n';
        }

        /// <summary>Splits the prompt into tokens of letters, apostrophes and hyphens.</summary>
        /// <param name="text">The prompt.</param>
        /// <returns>The tokens in document order; a token always starts with a letter.</returns>
        private static List<Token> Tokenize(string text)
        {
            List<Token> tokens = new List<Token>();
            int index = 0;
            while (index < text.Length)
            {
                if (!char.IsLetter(text[index]))
                {
                    index++;
                    continue;
                }

                int start = index;
                index++;
                while (index < text.Length && IsNameChar(text[index]))
                {
                    index++;
                }

                tokens.Add(new Token(text.Substring(start, index - start), start));
            }

            return tokens;
        }

        /// <summary>One token of the prompt: its text and its offset.</summary>
        private readonly struct Token
        {
            /// <summary>Creates a token.</summary>
            /// <param name="text">The token text.</param>
            /// <param name="start">The offset of the token in the prompt.</param>
            internal Token(string text, int start)
            {
                Text = text;
                this.start = start;
            }

            /// <summary>The exclusive end offset of the token in the prompt.</summary>
            internal int end { get { return start + Text.Length; } }

            /// <summary>The offset of the token in the prompt.</summary>
            internal int start { get; }

            /// <summary>The token text.</summary>
            internal string Text { get; }
        }
    }
}
