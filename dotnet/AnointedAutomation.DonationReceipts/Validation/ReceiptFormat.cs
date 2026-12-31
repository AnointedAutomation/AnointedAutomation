// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>Format checks for the text fields of receipt models.</summary>
    internal static class ReceiptFormat
    {
        /// <summary>Checks for a three letter upper case currency code.</summary>
        /// <param name="value">The text.</param>
        /// <returns>True when it is well formed.</returns>
        internal static bool IsCurrency(string value)
        {
            return ContentLength(value) == 3 && char.IsAsciiLetterUpper(value[0])
                && char.IsAsciiLetterUpper(value[1]) && char.IsAsciiLetterUpper(value[2]);
        }

        /// <summary>Checks for an employer identification number of two digits, a hyphen and seven digits.</summary>
        /// <param name="value">The text.</param>
        /// <returns>True when it is well formed.</returns>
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

        /// <summary>Checks for a language tag such as en or en-US.</summary>
        /// <param name="value">The text.</param>
        /// <returns>True when it is well formed.</returns>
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
        /// <summary>Gets the length of a value, not counting one trailing newline.</summary>
        /// <param name="value">The text.</param>
        /// <returns>The length.</returns>
        private static int ContentLength(string value)
        {
            return value.Length > 0 && value[value.Length - 1] == '\n' ? value.Length - 1 : value.Length;
        }
    }
}
