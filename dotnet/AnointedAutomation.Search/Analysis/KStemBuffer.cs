// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/util/OpenStringBuilder.java.
// Translated from Java to C#: only the members KStemmer uses.

using System;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>A growable char buffer with direct index access, the working word of <see cref="KStemmer"/>.</summary>
    internal sealed class KStemBuffer
    {
        private int _len;
        private char[] _buf = new char[32];

        /// <summary>The number of characters currently held in the buffer.</summary>
        public int Length => _len;

        /// <summary>Appends a string to the end of the word, growing the buffer when needed.</summary>
        /// <param name="s">The characters to append.</param>
        public void Append(string s)
        {
            Reserve(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                _buf[_len++] = s[i];
            }
        }

        /// <summary>Views the characters currently in the buffer without copying them.</summary>
        /// <returns>A span over the first <c>Length</c> characters.</returns>
        public ReadOnlySpan<char> AsSpan() => new ReadOnlySpan<char>(_buf, 0, _len);

        /// <summary>Reads one character of the word.</summary>
        /// <param name="index">The zero-based position to read.</param>
        /// <returns>The character at the index.</returns>
        public char CharAt(int index) => _buf[index];

        /// <summary>Grows the underlying array so that more characters can be written without reallocating.</summary>
        /// <param name="num">The number of additional characters needed beyond the current length.</param>
        public void Reserve(int num)
        {
            if (_len + num > _buf.Length)
            {
                Array.Resize(ref _buf, Math.Max(_buf.Length * 2, _len + num));
            }
        }

        /// <summary>Empties the buffer while keeping its allocated capacity.</summary>
        public void Reset() => _len = 0;

        /// <summary>Overwrites one character of the word.</summary>
        /// <param name="index">The zero-based position to overwrite.</param>
        /// <param name="ch">The replacement character.</param>
        public void SetCharAt(int index, char ch) => _buf[index] = ch;

        /// <summary>Truncates or extends the logical length of the word without changing the stored characters.</summary>
        /// <param name="length">The new length.</param>
        public void SetLength(int length) => _len = length;

        /// <summary>Copies the current word out as a string.</summary>
        /// <returns>The characters in the buffer as a string.</returns>
        public override string ToString() => new string(_buf, 0, _len);

        /// <summary>Appends without a capacity check beyond a resize (KStemmer reserves len + 10 up front).</summary>
        /// <param name="ch">The character to write at the end of the word; capacity must already have been reserved.</param>
        public void UnsafeWrite(char ch)
        {
            Reserve(1);
            _buf[_len++] = ch;
        }
    }
}
