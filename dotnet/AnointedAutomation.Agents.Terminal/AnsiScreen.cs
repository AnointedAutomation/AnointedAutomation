// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// Helpers for reading a captured terminal screen: removing colour escapes, taking the tail and hiding tokens.
    /// </summary>
    public static class AnsiScreen
    {
        private const string RedactedMarker = "[REDACTED]";

        // OSC: ESC ] ... terminated by BEL or ESC \. CSI: ESC [ parameters, intermediates, one final byte.
        private static readonly Regex EscapePattern = new Regex(
            "\\u001B\\][^\\u0007\\u001B]*(?:\\u0007|\\u001B\\\\)|\\u001B\\[[0-?]*[ -/]*[@-~]",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// Removes CSI (<c>ESC[...</c>) and OSC (<c>ESC]...</c> ended by BEL or <c>ESC\</c>) escape sequences.
        /// </summary>
        /// <param name="screen">Screen text, usually from <see cref="TmuxSession.CapturePaneAsync"/> with escapes.</param>
        /// <returns>The plain text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="screen"/> is null.</exception>
        public static string StripAnsi(string screen)
        {
            if (screen == null)
            {
                throw new ArgumentNullException(nameof(screen));
            }

            return EscapePattern.Replace(screen, string.Empty);
        }

        /// <summary>
        /// Takes the last characters of a screen after dropping the blank lines at its end.
        /// </summary>
        /// <param name="screen">Screen text.</param>
        /// <param name="maxChars">How many characters to keep, zero or more.</param>
        /// <returns>The whole trimmed screen when it is short enough, otherwise its last <paramref name="maxChars"/> characters.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="screen"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxChars"/> is negative.</exception>
        public static string Tail(string screen, int maxChars)
        {
            if (screen == null)
            {
                throw new ArgumentNullException(nameof(screen));
            }

            if (maxChars < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxChars), maxChars, "maxChars cannot be negative.");
            }

            int lastContent = screen.Length - 1;
            while (lastContent >= 0 && char.IsWhiteSpace(screen[lastContent]))
            {
                lastContent--;
            }

            int end = screen.IndexOf('\n', lastContent + 1);
            string trimmed = end < 0 ? screen : screen.Substring(0, end);
            trimmed = trimmed.TrimEnd('\r');
            if (trimmed.Length <= maxChars)
            {
                return trimmed;
            }

            return trimmed.Substring(trimmed.Length - maxChars);
        }

        /// <summary>
        /// Replaces every token that starts with one of the prefixes, so a screen can be posted without secrets.
        /// </summary>
        /// <param name="screen">Screen text.</param>
        /// <param name="tokenPrefixes">Prefixes such as <c>ghp_</c> or <c>github_pat_</c>; each plus the letters, digits and underscores after it is replaced by the prefix and <c>[REDACTED]</c>.</param>
        /// <returns>The screen with the tokens hidden. Running it again changes nothing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a prefix is empty.</exception>
        public static string Redact(string screen, IReadOnlyList<string> tokenPrefixes)
        {
            if (screen == null)
            {
                throw new ArgumentNullException(nameof(screen));
            }

            if (tokenPrefixes == null)
            {
                throw new ArgumentNullException(nameof(tokenPrefixes));
            }

            string redacted = screen;
            foreach (string prefix in tokenPrefixes)
            {
                if (string.IsNullOrEmpty(prefix))
                {
                    throw new ArgumentException("A token prefix cannot be empty.", nameof(tokenPrefixes));
                }

                Regex token = new Regex(Regex.Escape(prefix) + "[A-Za-z0-9_]+", RegexOptions.CultureInvariant);
                string replacement = prefix + RedactedMarker;
                redacted = token.Replace(redacted, match => replacement);
            }

            return redacted;
        }
    }
}
