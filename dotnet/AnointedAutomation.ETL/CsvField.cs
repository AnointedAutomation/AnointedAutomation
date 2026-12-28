// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Stateless RFC 4180 field escaping: when a field must be quoted, how to quote it, and how to reverse the quoting.
    /// This is the shared primitive the ETL reader and writer are built on; Reporting reuses it through a thin adapter.
    /// </summary>
    public static class CsvField
    {
        /// <summary>Characters that force a field to be quoted under RFC 4180.</summary>
        public static readonly char[] QuotingCharacters = { ',', '"', '\r', '\n' };

        /// <summary>True when <paramref name="field"/> must be quoted for <paramref name="delimiter"/>.</summary>
        /// <param name="field">The field value. May be null.</param>
        /// <param name="delimiter">The column delimiter.</param>
        /// <returns>True when the field contains the delimiter, a quote, a carriage return or a line feed.</returns>
        public static bool NeedsQuoting(string? field, char delimiter)
        {
            if (field == null)
            {
                return false;
            }
            if (field.IndexOfAny(QuotingCharacters) >= 0)
            {
                return true;
            }
            return field.IndexOf(delimiter) >= 0;
        }

        /// <summary>Quotes <paramref name="field"/> when needed, doubling any embedded quotes.</summary>
        /// <param name="field">The field value. May be null.</param>
        /// <param name="delimiter">The column delimiter.</param>
        /// <returns>The quoted field when needed, otherwise the field unchanged (or empty when null).</returns>
        public static string Quote(string? field, char delimiter)
        {
            if (field == null)
            {
                return string.Empty;
            }
            if (!NeedsQuoting(field, delimiter))
            {
                return field;
            }

            StringBuilder builder = new StringBuilder(field.Length + 2);
            builder.Append('"');
            for (int index = 0; index < field.Length; index++)
            {
                char ch = field[index];
                if (ch == '"')
                {
                    builder.Append("\"\"");
                }
                else
                {
                    builder.Append(ch);
                }
            }
            builder.Append('"');
            return builder.ToString();
        }

        /// <summary>Reverses <see cref="Quote"/>: strips a surrounding pair of quotes and halves doubled quotes.</summary>
        /// <param name="field">The field as read from a CSV record. May be null.</param>
        /// <returns>The unquoted value, or the field unchanged when it is not quoted.</returns>
        public static string Unquote(string? field)
        {
            if (field == null)
            {
                return string.Empty;
            }
            if (field.Length < 2 || field[0] != '"' || field[field.Length - 1] != '"')
            {
                return field;
            }

            StringBuilder builder = new StringBuilder(field.Length - 2);
            int index = 1;
            while (index < field.Length - 1)
            {
                char ch = field[index];
                if (ch == '"' && index + 1 < field.Length - 1 && field[index + 1] == '"')
                {
                    builder.Append('"');
                    index += 2;
                }
                else
                {
                    builder.Append(ch);
                    index++;
                }
            }
            return builder.ToString();
        }
    }
}
