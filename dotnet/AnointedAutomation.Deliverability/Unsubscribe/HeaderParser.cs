// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Deliverability.Unsubscribe
{
    /// <summary>
    /// Splits a raw header block into name and value pairs, unfolding folded lines per RFC 5322 section 2.2.3 and
    /// stopping at the first empty line, so a message body is never read as headers. Names and values are trimmed;
    /// duplicates are kept in order.
    /// </summary>
    internal static class HeaderParser
    {
        /// <summary>Parses a header block.</summary>
        /// <param name="raw">The header block text, with CRLF or LF line endings.</param>
        /// <returns>The headers in order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="raw"/> is null.</exception>
        /// <exception cref="ArgumentException">A line is not a header, or the block starts with a continuation line.</exception>
        internal static IReadOnlyList<KeyValuePair<string, string>> Parse(string raw)
        {
            if (raw == null)
            {
                throw new ArgumentNullException(nameof(raw));
            }

            List<KeyValuePair<string, string>> headers = new List<KeyValuePair<string, string>>();
            string[] lines = raw.Split('\n');
            string? name = null;
            StringBuilder value = new StringBuilder();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = TrimCarriageReturn(lines[i]);
                if (line.Length == 0)
                {
                    break;
                }

                if (line[0] == ' ' || line[0] == '\t')
                {
                    if (name == null)
                    {
                        throw new ArgumentException("A header block cannot start with a continuation line.", nameof(raw));
                    }
                    AppendContinuation(value, line);
                    continue;
                }

                FlushHeader(headers, name, value);
                string? headerName = ReadHeaderName(line, out int colon, out string? error);
                if (headerName == null)
                {
                    throw new ArgumentException(error!, nameof(raw));
                }
                name = headerName;
                value.Append(line.Substring(colon + 1).Trim());
            }

            FlushHeader(headers, name, value);
            return headers;
        }

        private static void AppendContinuation(StringBuilder value, string line)
        {
            value.Append(' ').Append(line.Trim());
        }

        private static void FlushHeader(List<KeyValuePair<string, string>> headers, string? name, StringBuilder value)
        {
            if (name != null)
            {
                headers.Add(new KeyValuePair<string, string>(name, value.ToString().Trim()));
                value.Clear();
            }
        }

        private static string? ReadHeaderName(string line, out int colon, out string? error)
        {
            colon = line.IndexOf(':');
            if (colon <= 0)
            {
                error = "The header block has a line that is not a header: " + line;
                return null;
            }
            string name = line.Substring(0, colon).Trim();
            if (name.Length == 0)
            {
                error = "The header block has a header with no name.";
                return null;
            }
            error = null;
            return name;
        }

        private static string TrimCarriageReturn(string line)
        {
            if (line.EndsWith("\r", StringComparison.Ordinal))
            {
                return line.Substring(0, line.Length - 1);
            }
            return line;
        }
    }
}
