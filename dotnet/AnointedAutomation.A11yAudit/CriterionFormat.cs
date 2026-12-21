// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.A11yAudit
{
    internal static class CriterionFormat
    {
        internal static bool IsCriterion(string value)
        {
            ReadOnlySpan<char> text = WithoutFinalLineFeed(value);
            if (text.Length < 5 || text.Length > 7 || !char.IsDigit(text[0]) || text[1] != '.')
            {
                return false;
            }

            int separator = text.Slice(2).IndexOf('.') + 2;
            return separator >= 3 && separator <= 4 && text.Length - separator <= 3
                && AllDigits(text.Slice(2, separator - 2)) && AllDigits(text.Slice(separator + 1));
        }

        internal static bool IsTag(string value)
        {
            ReadOnlySpan<char> text = WithoutFinalLineFeed(value);
            return (text.Length == 7 || text.Length == 8)
                && value.StartsWith("wcag", StringComparison.Ordinal) && AllDigits(text.Slice(4));
        }

        private static bool AllDigits(ReadOnlySpan<char> text)
        {
            foreach (char character in text)
            {
                if (!char.IsDigit(character))
                {
                    return false;
                }
            }
            return !text.IsEmpty;
        }

        // The original regex end anchor accepts a single trailing LF, without removing it from the stored value.
        private static ReadOnlySpan<char> WithoutFinalLineFeed(string value)
        {
            int length = value.Length;
            return value.AsSpan(0, length > 0 && value[length - 1] == '\n' ? length - 1 : length);
        }
    }
}
