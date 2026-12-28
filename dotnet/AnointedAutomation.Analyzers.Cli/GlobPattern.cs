// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// A glob matched against a repo-relative path with forward slashes. <c>**</c> crosses folders, <c>*</c> stays
    /// inside one folder and <c>?</c> is one character, so <c>**/*.g.cs</c> and <c>src/*.cs</c> both read as usual.
    /// A pattern without a slash also matches a file name at any depth, so <c>*.g.cs</c> covers the whole repository.
    /// </summary>
    internal sealed class GlobPattern
    {
        private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
        private readonly bool fileNameOnly;
        private readonly Regex regex;

        private GlobPattern(Regex regex, bool fileNameOnly)
        {
            this.regex = regex;
            this.fileNameOnly = fileNameOnly;
        }

        /// <summary>
        /// Decides whether a repo-relative path is excluded.
        /// </summary>
        /// <param name="relativePath">The path, with forward slashes.</param>
        /// <returns>True when the pattern matches.</returns>
        public bool IsMatch(string relativePath)
        {
            string normalized = relativePath.Replace('\\', '/');
            if (regex.IsMatch(normalized))
            {
                return true;
            }

            if (!fileNameOnly)
            {
                return false;
            }

            int slash = normalized.LastIndexOf('/');
            return slash >= 0 && regex.IsMatch(normalized.Substring(slash + 1));
        }

        /// <summary>
        /// Parses a glob.
        /// </summary>
        /// <param name="pattern">The glob.</param>
        /// <returns>The pattern.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pattern"/> is null.</exception>
        public static GlobPattern Parse(string pattern)
        {
            if (pattern == null)
            {
                throw new ArgumentNullException(nameof(pattern));
            }

            string normalized = pattern.Replace('\\', '/').Trim();
            return new GlobPattern(
                new Regex("^" + ToRegex(normalized) + "$", RegexOptions.CultureInvariant, MatchTimeout),
                normalized.IndexOf('/') < 0);
        }

        /// <summary>
        /// Translates a glob into a regular expression body, escaping everything that is not a wildcard.
        /// </summary>
        /// <param name="pattern">The glob.</param>
        /// <returns>The expression body.</returns>
        private static string ToRegex(string pattern)
        {
            StringBuilder expression = new StringBuilder();
            int index = 0;
            while (index < pattern.Length)
            {
                char character = pattern[index];
                if (character == '*' && index + 1 < pattern.Length && pattern[index + 1] == '*')
                {
                    index += 2;
                    if (index < pattern.Length && pattern[index] == '/')
                    {
                        // A leading "**/" also matches a file at the root, so it may match no folder at all.
                        index++;
                        expression.Append("(?:.*/)?");
                        continue;
                    }

                    expression.Append(".*");
                    continue;
                }

                if (character == '*')
                {
                    expression.Append("[^/]*");
                    index++;
                    continue;
                }

                if (character == '?')
                {
                    expression.Append("[^/]");
                    index++;
                    continue;
                }

                expression.Append(Regex.Escape(character.ToString()));
                index++;
            }

            return expression.ToString();
        }
    }
}
