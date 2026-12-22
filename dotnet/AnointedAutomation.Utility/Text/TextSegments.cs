// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Utility.Text
{
    /// <summary>Common text parsing operations.</summary>
    public static class TextSegments
    {
        /// <summary>
        /// Adds the segment being read to the list and starts a new one.
        /// </summary>
        /// <param name="segments">The segments read so far.</param>
        /// <param name="current">The segment being read.</param>
        public static void Flush(List<string> segments, StringBuilder current)
        {
            if (current.Length > 0)
            {
                segments.Add(current.ToString());
                current.Clear();
            }
        }

        /// <summary>Skips the whitespace at an offset.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The offset.</param>
        /// <returns>The offset of the first character that is not whitespace.</returns>
        public static int SkipSpaces(string text, int index)
        {
            int cursor = index;
            while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
            {
                cursor++;
            }

            return cursor;
        }
    }
}
