// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// A path glob matched against repository relative paths with forward slashes, ignoring case.
    /// </summary>
    /// <remarks>
    /// <c>*</c> matches within one segment, <c>?</c> one character other than a slash, and <c>**</c> any number of
    /// segments. A pattern with no slash matches a file or folder of that name at any depth. A trailing slash matches
    /// folders only. A leading <c>./</c> or <c>/</c> anchors nothing extra: every pattern is relative to the root.
    /// </remarks>
    internal sealed class PathGlob
    {
        /// <summary>
        /// The compiled matcher.
        /// </summary>
        private readonly Regex regex;

        /// <summary>
        /// Compiles a glob.
        /// </summary>
        /// <param name="pattern">The glob.</param>
        /// <exception cref="ArgumentException">The glob is null, blank, or reaches outside the root.</exception>
        public PathGlob(string pattern)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                throw new ArgumentException("An exclude glob must not be blank.", nameof(pattern));
            }

            string normalized = pattern.Trim().Replace('\\', '/');
            while (normalized.StartsWith("./", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2);
            }

            normalized = normalized.TrimStart('/');
            DirectoryOnly = normalized.EndsWith("/", StringComparison.Ordinal);
            normalized = normalized.TrimEnd('/');
            if (normalized.Length == 0)
            {
                throw new ArgumentException("The exclude glob '" + pattern + "' would exclude the whole checkout.", nameof(pattern));
            }

            foreach (string segment in normalized.Split('/'))
            {
                if (string.Equals(segment, "..", StringComparison.Ordinal))
                {
                    throw new ArgumentException("The exclude glob '" + pattern + "' reaches outside the checkout.", nameof(pattern));
                }
            }

            Pattern = DirectoryOnly ? normalized + "/" : normalized;
            string body = normalized.IndexOf('/') < 0 ? "**/" + normalized : normalized;
            regex = new Regex("^" + Translate(body) + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));
        }

        /// <summary>
        /// Whether the glob matches folders only.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool DirectoryOnly { get; }

        /// <summary>
        /// The glob as normalised: forward slashes, no leading <c>./</c>, and a trailing slash for a folder-only glob.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Pattern { get; }

        /// <summary>
        /// Tells whether the glob matches a path.
        /// </summary>
        /// <param name="relativePath">The repository relative path with forward slashes.</param>
        /// <param name="isDirectory">Whether the path is a folder.</param>
        /// <returns>True on a match.</returns>
        public bool IsMatch(string relativePath, bool isDirectory)
        {
            if (DirectoryOnly && !isDirectory)
            {
                return false;
            }

            return regex.IsMatch(relativePath);
        }

        /// <summary>
        /// Turns a glob body into a regular expression body.
        /// </summary>
        /// <param name="glob">The glob, normalised.</param>
        /// <returns>The regular expression body.</returns>
        private static string Translate(string glob)
        {
            StringBuilder builder = new StringBuilder();
            int i = 0;
            while (i < glob.Length)
            {
                char c = glob[i];
                if (c == '*' && i + 1 < glob.Length && glob[i + 1] == '*')
                {
                    bool slashAfter = i + 2 < glob.Length && glob[i + 2] == '/';
                    builder.Append(slashAfter ? "(?:.*/)?" : ".*");
                    i += slashAfter ? 3 : 2;
                    continue;
                }

                if (c == '*')
                {
                    builder.Append("[^/]*");
                }
                else if (c == '?')
                {
                    builder.Append("[^/]");
                }
                else
                {
                    builder.Append(Regex.Escape(c.ToString()));
                }

                i++;
            }

            return builder.ToString();
        }
    }
}
