// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/miscellaneous/WordDelimiterGraphFilter.java.
// Translated from Java to C#: the flag int became WordDelimiterOptions, the attribute stream became a
// token list with absolute positions; bufferWordParts, the concatenation rules and the part sort (start
// offset ascending, end offset descending, stable) are unchanged. Protected words and custom char type
// tables are not ported.

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Which word delimiter outputs to produce (Lucene's WordDelimiterGraphFilter flags).</summary>
    public sealed class WordDelimiterOptions
    {
        /// <summary>Whether to emit all parts joined into one token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool CatenateAll { get; init; }
        /// <summary>Whether to emit the number parts joined into one token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool CatenateNumbers { get; init; }
        /// <summary>Whether to emit the word parts joined into one token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool CatenateWords { get; init; }
        /// <summary>Whether to emit the number parts of a split term.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool GenerateNumberParts { get; init; }
        /// <summary>Whether to emit the word parts of a split term.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool GenerateWordParts { get; init; }
        /// <summary>Whether to also emit the original term.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool PreserveOriginal { get; init; }
        /// <summary>Whether to split where letter case changes.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool SplitOnCaseChange { get; init; }
        /// <summary>Whether to split between letters and digits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool SplitOnNumerics { get; init; }
        /// <summary>Whether to remove a trailing possessive "s".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public bool StemEnglishPossessive { get; init; }
    }

    /// <summary>Splits words into subwords and emits catenations as a token graph (position lengths).</summary>
    public sealed class WordDelimiterGraphFilter : ITokenFilter
    {
        private readonly WordDelimiterOptions _options;

        /// <summary>
        /// Initializes a new instance of the <see cref="WordDelimiterGraphFilter"/> class.
        /// </summary>
        /// <param name="options">The options.</param>
        public WordDelimiterGraphFilter(WordDelimiterOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            _options = options;
        }

        /// <inheritdoc/>
        public List<Token> Apply(List<Token> tokens)
        {
            if (tokens == null)
            {
                throw new ArgumentNullException(nameof(tokens));
            }
            List<Token> output = new List<Token>(tokens.Count * 2);
            State state = new State
            {
                Iterator = new WordDelimiterIterator(_options.SplitOnCaseChange, _options.SplitOnNumerics, _options.StemEnglishPossessive),
            };
            int lastOld = -1;
            int lastNew = -1;
            int lastSpan = 1;
            foreach (Token token in tokens)
            {
                int basePos;
                if (token.Position == lastOld)
                {
                    basePos = lastNew;
                }
                else
                {
                    basePos = lastOld < 0 ? token.Position : lastNew + lastSpan + (token.Position - lastOld - 1);
                    lastOld = token.Position;
                    lastNew = basePos;
                    lastSpan = 1;
                }
                int span = Split(token, basePos, state, output);
                if (span > lastSpan)
                {
                    lastSpan = span;
                }
            }
            return output;
        }

        /// <summary>Records a pending part and stamps it with its creation order.</summary>
        /// <param name="st">The split state of the current token.</param>
        /// <param name="part">The part to add.</param>
        /// <returns>The part that was added.</returns>
        private static Part AddPart(State st, Part part)
        {
            part.Order = st.Parts.Count;
            st.Parts.Add(part);
            return part;
        }

        /// <summary>Adds the current subword as a part at the next position.</summary>
        /// <param name="st">The split state of the current token.</param>
        private static void AppendCurrent(State st)
        {
            AddPart(st, new Part
            {
                StartPos = st.WordPos,
                EndPos = st.WordPos + 1,
                StartPart = st.Iterator.Current,
                EndPart = st.Iterator.End,
            });
            st.WordPos++;
        }

        /// <summary>Walks the subwords of the token, creating parts and concatenations according to the options.</summary>
        /// <param name="st">The split state of the current token.</param>
        private void CollectSubwords(State st)
        {
            WordDelimiterIterator iterator = st.Iterator;
            while (iterator.End != WordDelimiterIterator.Done)
            {
                int wordType = iterator.Type();
                if (!st.Concat.IsEmpty && (st.Concat.Type & wordType) == 0)
                {
                    FlushConcatenation(st, st.Concat);
                }
                if (ShouldConcatenate(wordType))
                {
                    Concatenate(st, st.Concat);
                }
                if (_options.CatenateAll)
                {
                    Concatenate(st, st.ConcatAll);
                }
                if (ShouldGenerateParts(wordType))
                {
                    AppendCurrent(st);
                }
                iterator.Next();
            }
            if (!st.Concat.IsEmpty)
            {
                FlushConcatenation(st, st.Concat);
            }
            FlushAll(st);
        }

        /// <summary>Smaller start offset first, then longer end offset; stable.</summary>
        /// <param name="a">The first part.</param>
        /// <param name="b">The second part.</param>
        /// <returns>A negative number when <paramref name="a"/> sorts first, a positive number when <paramref name="b"/> does, and 0 when equal.</returns>
        private static int ComparePart(Part a, Part b)
        {
            int cmp = a.StartPart.CompareTo(b.StartPart);
            if (cmp != 0)
            {
                return cmp;
            }
            cmp = b.EndPart.CompareTo(a.EndPart);
            if (cmp != 0)
            {
                return cmp;
            }
            return a.Order.CompareTo(b.Order);
        }

        /// <summary>Appends the current subword to a concatenation, starting it if it is empty.</summary>
        /// <param name="st">The split state of the current token.</param>
        /// <param name="concatenation">The concatenation to grow.</param>
        private static void Concatenate(State st, Concatenation concatenation)
        {
            WordDelimiterIterator iterator = st.Iterator;
            if (concatenation.IsEmpty)
            {
                concatenation.Type = iterator.Type();
                concatenation.StartPart = iterator.Current;
                concatenation.StartPos = st.WordPos;
            }
            concatenation.Append(st.Text, iterator.Current, iterator.End - iterator.Current);
            concatenation.EndPart = iterator.End;
        }

        /// <summary>Builds the output token for a part, narrowing the offsets only when they match the term length.</summary>
        /// <param name="token">The token being split.</param>
        /// <param name="part">The part to emit.</param>
        /// <param name="basePos">The position the split token starts at.</param>
        /// <param name="output">The list the new token is added to.</param>
        private static void Emit(Token token, Part part, int basePos, List<Token> output)
        {
            string term = part.Term != null ? part.Term : token.Term.Substring(part.StartPart, part.EndPart - part.StartPart);
            bool adjust = token.EndOffset - token.StartOffset == token.Term.Length;
            int start = adjust ? token.StartOffset + part.StartPart : token.StartOffset;
            int end = adjust ? token.StartOffset + part.EndPart : token.EndOffset;
            TokenType type = part.Term != null ? TokenType.Catenation : token.Type;
            output.Add(new Token(term, basePos + part.StartPos, Math.Max(1, part.EndPos - part.StartPos), start, end, type));
        }

        /// <summary>Writes the catenate-all part when it covers more subwords than the last concatenation, then clears it.</summary>
        /// <param name="st">The split state of the current token.</param>
        private static void FlushAll(State st)
        {
            if (!st.ConcatAll.IsEmpty)
            {
                if (st.ConcatAll.SubwordCount > st.LastConcatCount)
                {
                    if (st.WordPos == st.ConcatAll.StartPos)
                    {
                        st.WordPos++;
                    }
                    Write(st, st.ConcatAll);
                }
                st.ConcatAll.Clear();
            }
        }

        /// <summary>Writes a finished concatenation, unless it is a single subword already emitted as a part, then clears it.</summary>
        /// <param name="st">The split state of the current token.</param>
        /// <param name="concat">The concatenation to finish.</param>
        private void FlushConcatenation(State st, Concatenation concat)
        {
            if (st.WordPos == concat.StartPos)
            {
                st.WordPos++;
            }
            st.LastConcatCount = concat.SubwordCount;
            if (concat.SubwordCount != 1 || !ShouldGenerateParts(concat.Type))
            {
                Write(st, concat);
            }
            concat.Clear();
        }

        /// <summary>Resets the state for a new token and collects its parts.</summary>
        /// <param name="st">The split state to reuse.</param>
        /// <param name="text">The characters of the token.</param>
        /// <returns>The part that preserves the original term, or <c>null</c> when originals are not preserved.</returns>
        private Part? PrepareParts(State st, char[] text)
        {
            WordDelimiterIterator iterator = st.Iterator;
            st.Text = text;
            st.Parts.Clear();
            st.Concat.Clear();
            st.ConcatAll.Clear();
            st.WordPos = 0;
            st.LastConcatCount = 0;
            Part? original = null;
            if (_options.PreserveOriginal)
            {
                original = AddPart(st, new Part { EndPos = 1, EndPart = text.Length });
            }
            if (iterator.IsSingleWord())
            {
                AppendCurrent(st);
                iterator.Next();
            }
            else
            {
                CollectSubwords(st);
            }
            return original;
        }

        /// <summary>Tells whether subwords of a type are to be concatenated.</summary>
        /// <param name="wordType">The type flags of the subword.</param>
        /// <returns><c>true</c> if the matching catenate option is on.</returns>
        private bool ShouldConcatenate(int wordType)
        {
            return (_options.CatenateWords && WordDelimiterIterator.IsAlpha(wordType))
                || (_options.CatenateNumbers && WordDelimiterIterator.IsDigit(wordType));
        }

        /// <summary>Tells whether subwords of a type are emitted on their own.</summary>
        /// <param name="wordType">The type flags of the subword.</param>
        /// <returns><c>true</c> if the matching generate option is on.</returns>
        private bool ShouldGenerateParts(int wordType)
        {
            return (_options.GenerateWordParts && WordDelimiterIterator.IsAlpha(wordType))
                || (_options.GenerateNumberParts && WordDelimiterIterator.IsDigit(wordType));
        }

        /// <summary>Emits the token's parts at <paramref name="basePos"/>; returns the positions consumed (0 when dropped).</summary>
        /// <param name="token">The token to split.</param>
        /// <param name="basePos">The position the token starts at in the output.</param>
        /// <param name="st">The split state to reuse.</param>
        /// <param name="output">The list the resulting tokens are added to.</param>
        /// <returns>The number of positions consumed.</returns>
        private int Split(Token token, int basePos, State st, List<Token> output)
        {
            char[] text = token.Term.ToCharArray();
            int termLength = text.Length;
            WordDelimiterIterator iterator = st.Iterator;
            iterator.SetText(text, termLength);
            iterator.Next();
            if (iterator.Current == 0 && iterator.End == termLength)
            {
                output.Add(token.WithPosition(basePos, token.PositionLength));
                return token.PositionLength;
            }
            if (iterator.End == WordDelimiterIterator.Done)
            {
                if (!_options.PreserveOriginal)
                {
                    return 1;
                }
                output.Add(token.WithPosition(basePos, token.PositionLength));
                return token.PositionLength;
            }

            Part? original = PrepareParts(st, text);
            if (original != null)
            {
                if (st.WordPos == 0)
                {
                    st.WordPos++;
                }
                original.EndPos = st.WordPos;
            }

            int first = original != null ? 1 : 0;
            List<Part> sorted = st.Parts.GetRange(first, st.Parts.Count - first);
            sorted.Sort(ComparePart);
            int span = Math.Max(1, st.WordPos);
            if (original != null)
            {
                Emit(token, original, basePos, output);
            }
            foreach (Part part in sorted)
            {
                Emit(token, part, basePos, output);
            }
            return span;
        }

        /// <summary>Turns a concatenation into a pending part.</summary>
        /// <param name="st">The split state of the current token.</param>
        /// <param name="concat">The concatenation to write.</param>
        private static void Write(State st, Concatenation concat)
        {
            AddPart(st, new Part
            {
                Term = concat.Buffer.ToString(),
                StartPos = concat.StartPos,
                EndPos = st.WordPos,
                StartPart = concat.StartPart,
                EndPart = concat.EndPart,
            });
        }

        /// <summary>A run of adjacent subwords being joined into one term.</summary>
        private sealed class Concatenation
        {
            public readonly StringBuilder Buffer = new StringBuilder();
            public int EndPart;
            public int StartPart;
            public int StartPos;
            public int SubwordCount;
            public int Type;

            /// <summary>Whether no subword has been appended yet.</summary>
            public bool IsEmpty => Buffer.Length == 0;

            /// <summary>Appends one subword.</summary>
            /// <param name="text">The characters of the token.</param>
            /// <param name="offset">The start of the subword.</param>
            /// <param name="length">The length of the subword.</param>
            public void Append(char[] text, int offset, int length)
            {
                Buffer.Append(text, offset, length);
                SubwordCount++;
            }

            /// <summary>Empties the concatenation so it can be reused.</summary>
            public void Clear()
            {
                Buffer.Clear();
                StartPart = EndPart = Type = SubwordCount = 0;
            }
        }

        /// <summary>A pending output token: its character range in the original term and the positions it covers.</summary>
        private sealed class Part
        {
            public int EndPart;
            public int EndPos;
            public int Order;
            public int StartPart;
            public int StartPos;
            public string? Term;
        }

        /// <summary>Per call state (the filter itself stays immutable and thread safe).</summary>
        private sealed class State
        {
            public readonly Concatenation Concat = new Concatenation();
            public readonly Concatenation ConcatAll = new Concatenation();
            public readonly List<Part> Parts = new List<Part>();
            public int LastConcatCount;
            public int WordPos;
            public required WordDelimiterIterator Iterator;
            public char[] Text = Array.Empty<char>();
        }
    }
}
