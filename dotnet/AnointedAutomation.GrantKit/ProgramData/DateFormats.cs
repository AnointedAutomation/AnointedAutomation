// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.ProgramData
{
    /// <summary>
    /// The custom date formats the <c>date-format</c> transform accepts. A format is a list of the tokens below and of
    /// the literal characters '-' '/' '.' ':' ',' 'T' ' ' '_', so a format either reads or is refused when the template
    /// is made; nothing throws in the middle of a map.
    /// </summary>
    internal static class DateFormats
    {
        private static readonly string[] Tokens = { "yyyy", "yy", "MMM", "MM", "M", "dd", "d", "HH", "H", "mm", "m", "ss", "s" };

        private const string Literals = "-/.:, T_";

        internal static bool IsSupported(string format)
        {
            if (string.IsNullOrEmpty(format))
            {
                return false;
            }
            int position = 0;
            while (position < format.Length)
            {
                bool token = false;
                for (int i = 0; i < Tokens.Length; i++)
                {
                    string candidate = Tokens[i];
                    if (position + candidate.Length <= format.Length
                        && string.CompareOrdinal(format, position, candidate, 0, candidate.Length) == 0)
                    {
                        position = position + candidate.Length;
                        token = true;
                        break;
                    }
                }
                if (token)
                {
                    continue;
                }
                if (Literals.IndexOf(format[position]) < 0)
                {
                    return false;
                }
                position++;
            }
            return true;
        }
    }
}
