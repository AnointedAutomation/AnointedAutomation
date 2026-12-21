// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts
{
    internal static class ReceiptFormat
    {
        internal static bool IsCurrency(string value)
        {
            return ContentLength(value) == 3 && char.IsAsciiLetterUpper(value[0])
                && char.IsAsciiLetterUpper(value[1]) && char.IsAsciiLetterUpper(value[2]);
        }

        internal static bool IsEin(string value)
        {
            if (ContentLength(value) != 10 || value[2] != '-')
            {
                return false;
            }
            for (int i = 0; i < 10; i++)
            {
                if (i != 2 && !char.IsDigit(value[i]))
                {
                    return false;
                }
            }
            return true;
        }

        internal static bool IsLanguage(string value)
        {
            int length = ContentLength(value);
            if ((length != 2 && length != 5) || !char.IsAsciiLetterLower(value[0]) || !char.IsAsciiLetterLower(value[1]))
            {
                return false;
            }
            return length == 2 || (value[2] == '-' && char.IsAsciiLetterUpper(value[3]) && char.IsAsciiLetterUpper(value[4]));
        }

        // Preserve the former end anchor, which accepts a single trailing LF.
        private static int ContentLength(string value)
        {
            return value.Length > 0 && value[value.Length - 1] == '\n' ? value.Length - 1 : value.Length;
        }
    }
}
