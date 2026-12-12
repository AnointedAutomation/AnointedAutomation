// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.ProgramData
{
    /// <summary>
    /// The named transforms a report field may apply to a program-data value. Every transform is pure: it reads a value
    /// and an optional argument and writes text, or says that the value is not the shape it reads. Money and counts are
    /// <see cref="decimal"/>, never <see cref="double"/>, and every number is written with the invariant culture, so the
    /// same inputs always give the same text.
    /// <para>
    /// <c>sum</c> adds an array of numbers; <c>count</c> counts the items of an array; <c>average</c> takes the mean of
    /// an array of numbers, rounded to the decimals of its argument (default 2); <c>percent</c> writes a ratio as a
    /// percentage with the decimals of its argument (default 1); <c>join</c> joins an array of strings with its argument
    /// as the separator (default ", "); <c>date-format</c> writes an ISO 8601 date with its argument as the format
    /// (default "yyyy-MM-dd"); <c>round</c> rounds a number half away from zero to the decimals of its argument (default
    /// 0); and <c>currency</c> writes a number with two decimals and, when its argument names a code, the code after a
    /// space.
    /// </para>
    /// </summary>
    public static class Transforms
    {
        private static readonly string[] Known =
            { "sum", "count", "average", "percent", "join", "date-format", "round", "currency" };

        private static readonly string[] DatePatterns =
            { "O", "yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd" };

        /// <summary>The transform names, in the order the README lists them.</summary>
        public static IReadOnlyList<string> Names { get { return Array.AsReadOnly(Known); } }

        /// <summary>The transform names as one sentence, for an error message.</summary>
        public static string NamesText { get { return string.Join(", ", Known); } }

        /// <summary>Tells whether a name is one of the transforms.</summary>
        /// <param name="name">The name to check.</param>
        /// <returns>True when the name is a transform.</returns>
        public static bool IsKnown(string name)
        {
            if (name == null)
            {
                return false;
            }
            for (int i = 0; i < Known.Length; i++)
            {
                if (string.Equals(Known[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Tells whether a transform can read an argument, with no value in hand.</summary>
        /// <param name="name">The transform name.</param>
        /// <param name="argument">The argument, or null for the transform's default.</param>
        /// <returns>True when the transform knows the name and can read the argument.</returns>
        public static bool IsArgumentValid(string name, string? argument)
        {
            if (!IsKnown(name))
            {
                return false;
            }
            if (argument == null)
            {
                return true;
            }
            if (string.Equals(name, "join", StringComparison.Ordinal))
            {
                return true;
            }
            if (string.Equals(name, "currency", StringComparison.Ordinal))
            {
                return IsCurrencyCode(argument);
            }
            if (string.Equals(name, "date-format", StringComparison.Ordinal))
            {
                return DateFormats.IsSupported(argument);
            }
            if (string.Equals(name, "sum", StringComparison.Ordinal)
                || string.Equals(name, "count", StringComparison.Ordinal))
            {
                return false;
            }
            return ReadDecimals(argument) >= 0;
        }

        /// <summary>Applies a transform to a value.</summary>
        /// <param name="name">The transform name.</param>
        /// <param name="value">The value the field's path reached.</param>
        /// <param name="argument">The argument, or null for the transform's default.</param>
        /// <param name="text">The text the transform wrote, or an empty string when it wrote none.</param>
        /// <returns>What the transform did.</returns>
        public static TransformStatus Apply(string name, JsonElement value, string? argument, out string text)
        {
            text = string.Empty;
            if (!IsArgumentValid(name, argument))
            {
                return TransformStatus.Unknown;
            }
            if (string.Equals(name, "sum", StringComparison.Ordinal))
            {
                List<decimal> numbers;
                if (!TryReadNumbers(value, out numbers))
                {
                    return TransformStatus.TypeMismatch;
                }
                decimal sum = 0m;
                for (int i = 0; i < numbers.Count; i++)
                {
                    sum = sum + numbers[i];
                }
                text = sum.ToString(CultureInfo.InvariantCulture);
                return TransformStatus.Ok;
            }
            if (string.Equals(name, "count", StringComparison.Ordinal))
            {
                if (value.ValueKind != JsonValueKind.Array)
                {
                    return TransformStatus.TypeMismatch;
                }
                text = value.GetArrayLength().ToString(CultureInfo.InvariantCulture);
                return TransformStatus.Ok;
            }
            if (string.Equals(name, "average", StringComparison.Ordinal))
            {
                List<decimal> numbers;
                if (!TryReadNumbers(value, out numbers))
                {
                    return TransformStatus.TypeMismatch;
                }
                if (numbers.Count == 0)
                {
                    return TransformStatus.TypeMismatch;
                }
                decimal sum = 0m;
                for (int i = 0; i < numbers.Count; i++)
                {
                    sum = sum + numbers[i];
                }
                decimal mean = decimal.Round(sum / numbers.Count, ReadDecimals(argument, 2), MidpointRounding.AwayFromZero);
                text = mean.ToString(CultureInfo.InvariantCulture);
                return TransformStatus.Ok;
            }
            if (string.Equals(name, "percent", StringComparison.Ordinal))
            {
                decimal number;
                if (!TryReadNumber(value, out number))
                {
                    return TransformStatus.TypeMismatch;
                }
                decimal percent = decimal.Round(
                    number * 100m,
                    ReadDecimals(argument, 1),
                    MidpointRounding.AwayFromZero);
                text = percent.ToString(CultureInfo.InvariantCulture) + "%";
                return TransformStatus.Ok;
            }
            if (string.Equals(name, "join", StringComparison.Ordinal))
            {
                if (value.ValueKind != JsonValueKind.Array)
                {
                    return TransformStatus.TypeMismatch;
                }
                string separator = ", ";
                if (argument != null)
                {
                    separator = argument;
                }
                StringBuilder builder = new StringBuilder();
                int index = 0;
                foreach (JsonElement item in value.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String)
                    {
                        return TransformStatus.TypeMismatch;
                    }
                    string? part = item.GetString();
                    if (part == null)
                    {
                        return TransformStatus.TypeMismatch;
                    }
                    if (index > 0)
                    {
                        builder.Append(separator);
                    }
                    builder.Append(part);
                    index++;
                }
                text = builder.ToString();
                return TransformStatus.Ok;
            }
            if (string.Equals(name, "date-format", StringComparison.Ordinal))
            {
                if (value.ValueKind != JsonValueKind.String)
                {
                    return TransformStatus.TypeMismatch;
                }
                string? iso = value.GetString();
                if (iso == null)
                {
                    return TransformStatus.TypeMismatch;
                }
                // Exact patterns only: a lenient parse would read "15 January" with the current year, and the same
                // program data would then give different text on different days.
                DateTimeOffset instant;
                if (!DateTimeOffset.TryParseExact(
                        iso,
                        DatePatterns,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out instant))
                {
                    return TransformStatus.TypeMismatch;
                }
                string format = "yyyy-MM-dd";
                if (argument != null)
                {
                    format = argument;
                }
                text = instant.ToString(format, CultureInfo.InvariantCulture);
                return TransformStatus.Ok;
            }
            if (string.Equals(name, "round", StringComparison.Ordinal))
            {
                decimal number;
                if (!TryReadNumber(value, out number))
                {
                    return TransformStatus.TypeMismatch;
                }
                decimal rounded = decimal.Round(number, ReadDecimals(argument, 0), MidpointRounding.AwayFromZero);
                text = rounded.ToString(CultureInfo.InvariantCulture);
                return TransformStatus.Ok;
            }
            if (string.Equals(name, "currency", StringComparison.Ordinal))
            {
                decimal number;
                if (!TryReadNumber(value, out number))
                {
                    return TransformStatus.TypeMismatch;
                }
                string amount = number.ToString("#,##0.00", CultureInfo.InvariantCulture);
                if (argument != null)
                {
                    amount = amount + " " + argument;
                }
                text = amount;
                return TransformStatus.Ok;
            }
            return TransformStatus.Unknown;
        }

        private static bool TryReadNumbers(JsonElement value, out List<decimal> numbers)
        {
            numbers = new List<decimal>();
            if (value.ValueKind != JsonValueKind.Array)
            {
                return false;
            }
            foreach (JsonElement item in value.EnumerateArray())
            {
                decimal number;
                if (!TryReadNumber(item, out number))
                {
                    return false;
                }
                numbers.Add(number);
            }
            return true;
        }

        private static bool TryReadNumber(JsonElement value, out decimal number)
        {
            number = 0m;
            if (value.ValueKind != JsonValueKind.Number)
            {
                return false;
            }
            return value.TryGetDecimal(out number);
        }

        private static int ReadDecimals(string? argument, int fallback)
        {
            if (argument == null)
            {
                return fallback;
            }
            int decimals = ReadDecimals(argument);
            if (decimals < 0)
            {
                return fallback;
            }
            return decimals;
        }

        private static int ReadDecimals(string argument)
        {
            int decimals;
            if (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out decimals))
            {
                return -1;
            }
            if (decimals < 0 || decimals > 6)
            {
                return -1;
            }
            return decimals;
        }

        private static bool IsCurrencyCode(string argument)
        {
            if (argument.Length == 0 || argument.Length > 10)
            {
                return false;
            }
            for (int i = 0; i < argument.Length; i++)
            {
                char c = argument[i];
                if (c < 'A' || c > 'Z')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
