// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Makes model text safe inside a <c>///</c> comment.
    /// </summary>
    internal static class DocText
    {
        /// <summary>
        /// Escapes every text for XML and ends its lines with a line feed.
        /// </summary>
        /// <param name="tags">Plain text by tag key.</param>
        /// <returns>XML content by tag key.</returns>
        public static IReadOnlyDictionary<string, string> Escaped(IReadOnlyDictionary<string, string> tags)
        {
            return tags.ToDictionary(pair => pair.Key, pair => string.Join("\n", Lines(pair.Value)), StringComparer.Ordinal);
        }

        /// <summary>
        /// Splits text on every character C# reads as a line break, so none of it can end up outside the comment,
        /// drops control characters and blank lines, and escapes the rest for XML.
        /// </summary>
        /// <param name="text">The plain text.</param>
        /// <returns>The escaped lines.</returns>
        public static IReadOnlyList<string> Lines(string text)
        {
            return text.ReplaceLineEndings("\n")
                .Split('\n')
                .Select(line => new string(line.Where(character => !char.IsControl(character) || character == '\t').ToArray()).Trim())
                .Where(line => line.Length > 0)
                .Select(line => line
                    .Replace("&", "&amp;", StringComparison.Ordinal)
                    .Replace("<", "&lt;", StringComparison.Ordinal)
                    .Replace(">", "&gt;", StringComparison.Ordinal))
                .ToList();
        }
    }
}
