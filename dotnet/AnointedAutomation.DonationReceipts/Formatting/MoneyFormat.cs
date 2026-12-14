// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Globalization;
using System.Text;

namespace AnointedAutomation.DonationReceipts.Formatting
{
    /// <summary>
    /// Formats integer minor units as US dollars with a grouping comma and two decimals, for example <c>$1,234.56</c>.
    /// The output is built from integer arithmetic and the invariant culture only, so it is the same on every machine
    /// and does not depend on the caller's locale.
    /// </summary>
    public static class MoneyFormat
    {
        /// <summary>Formats minor units as US dollars.</summary>
        /// <param name="minor">The amount in integer minor units (cents). A negative amount keeps its sign.</param>
        /// <returns>The amount as <c>$1,234.56</c>.</returns>
        public static string Usd(long minor)
        {
            bool isNegative = minor < 0L;
            ulong magnitude = isNegative ? (ulong)(-(minor + 1L)) + 1UL : (ulong)minor;
            ulong dollars = magnitude / 100UL;
            ulong cents = magnitude % 100UL;

            string digits = dollars.ToString(CultureInfo.InvariantCulture);
            StringBuilder builder = new StringBuilder(digits.Length + 5);
            if (isNegative)
            {
                builder.Append('-');
            }
            builder.Append('$');
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0)
                {
                    builder.Append(',');
                }
                builder.Append(digits[i]);
            }
            builder.Append('.');
            if (cents < 10UL)
            {
                builder.Append('0');
            }
            builder.Append(cents.ToString(CultureInfo.InvariantCulture));
            return builder.ToString();
        }
    }
}
