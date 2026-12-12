// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The named transforms a report field may apply to the values its path reached. Every transform is pure: it reads
    /// values and writes text, or says that the values are not the shape it reads. Money and counts are
    /// <see cref="decimal"/>, never <see cref="double"/>, and every number is written with the invariant culture, so
    /// the same inputs always give the same text.
    /// <para>
    /// A template writes a transform as <c>name</c> or <c>name:argument</c>: <c>sum</c>, <c>average</c> and
    /// <c>count</c> take no argument; <c>percent:</c> optionally takes the path of the denominator and, without one,
    /// writes the value as a percentage; <c>join:</c> takes a separator (default <c>", "</c>);
    /// <c>date-format:</c> takes a .NET custom date format (default <c>yyyy-MM-dd</c>); <c>round:</c> takes 0 to 6
    /// decimals; and <c>currency:</c> takes a three-letter upper-case code. A missing argument where one is required, an
    /// argument where none is allowed, or an argument no transform can read makes the name unknown to a loader.
    /// </para>
    /// </summary>
    public static class TransformRegistry
    {
        private static readonly string[] Known =
            { "sum", "average", "count", "percent", "join", "date-format", "round", "currency" };

        private static readonly string[] DateTokens =
            { "yyyy", "yy", "MMM", "MM", "M", "dd", "d", "HH", "H", "mm", "m", "ss", "s" };

        private const string DateLiterals = "-/.:, T_";

        /// <summary>The transform names.</summary>
        public static IReadOnlyList<string> Names
        {
            get { return Array.AsReadOnly(Known); }
        }

        /// <summary>The transform names as one sentence, for an error message.</summary>
        public static string NamesText
        {
            get { return string.Join(", ", Known); }
        }

        /// <summary>
        /// Tells whether a transform as a template writes it is one the kit knows and can read.
        /// </summary>
        /// <param name="name">The transform text, for example <c>sum</c> or <c>currency:USD</c>. Not null.</param>
        /// <returns>True when the name and its argument are valid. The check is ordinal and case sensitive.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public static bool IsKnown(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            TransformSpec? spec;
            string? error;
            return TryParse(name, out spec, out error);
        }

        /// <summary>Parses a transform as a template writes it.</summary>
        /// <param name="text">The transform text, for example <c>currency:USD</c>.</param>
        /// <returns>The parsed transform.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="ArgumentException">The name is unknown, an argument is missing or not allowed, or the
        /// argument cannot be read.</exception>
        public static TransformSpec Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            TransformSpec? spec;
            string? error;
            if (!TryParse(text, out spec, out error))
            {
                throw new ArgumentException(error, nameof(text));
            }
            if (spec == null)
            {
                throw new ArgumentException("A transform needs a name.", nameof(text));
            }
            return spec;
        }

        /// <summary>Parses a transform without throwing, so a loader can name the field and the position.</summary>
        internal static bool TryParse(string? text, out TransformSpec? spec, out string? error)
        {
            spec = null;
            error = null;
            if (text == null)
            {
                error = "A transform needs a name.";
                return false;
            }
            if (text.Length == 0)
            {
                error = "A transform needs a name, and the text is empty.";
                return false;
            }
            string name = text;
            string? argument = null;
            int colon = text.IndexOf(':');
            if (colon >= 0)
            {
                name = text.Substring(0, colon);
                argument = text.Substring(colon + 1);
            }
            if (!IsNameKnown(name))
            {
                error = "The transform '" + name + "' is unknown; the transforms are " + NamesText + ".";
                return false;
            }
            if (string.Equals(name, "percent", StringComparison.Ordinal))
            {
                if (argument == null)
                {
                    spec = new TransformSpec(name, null, null);
                    return true;
                }
                DataPath? path;
                string? pathError;
                if (!DataPath.TryParse(argument, out path, out pathError))
                {
                    error = "The percent argument is not a data path: " + pathError;
                    return false;
                }
                if (path == null)
                {
                    error = "The percent argument is not a data path.";
                    return false;
                }
                spec = new TransformSpec(name, argument, path);
                return true;
            }
            if (string.Equals(name, "sum", StringComparison.Ordinal)
                || string.Equals(name, "average", StringComparison.Ordinal)
                || string.Equals(name, "count", StringComparison.Ordinal))
            {
                if (argument != null)
                {
                    error = "The transform '" + name + "' takes no argument.";
                    return false;
                }
                spec = new TransformSpec(name, null, null);
                return true;
            }
            if (string.Equals(name, "join", StringComparison.Ordinal))
            {
                if (argument != null && argument.Length == 0)
                {
                    error = "The join argument is a separator and cannot be empty.";
                    return false;
                }
                spec = new TransformSpec(name, argument, null);
                return true;
            }
            if (string.Equals(name, "date-format", StringComparison.Ordinal))
            {
                if (argument == null)
                {
                    spec = new TransformSpec(name, null, null);
                    return true;
                }
                if (!IsDateFormat(argument))
                {
                    error = "The date format '" + argument + "' holds tokens this kit does not read; use yyyy yy MMM MM M dd d HH H mm m ss s and the literals -/.:, T_.";
                    return false;
                }
                spec = new TransformSpec(name, argument, null);
                return true;
            }
            if (string.Equals(name, "round", StringComparison.Ordinal))
            {
                if (argument == null)
                {
                    error = "The transform 'round' needs a number of decimals, 0 to 6.";
                    return false;
                }
                int decimals;
                if (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out decimals)
                    || decimals < 0
                    || decimals > 6)
                {
                    error = "The round argument '" + argument + "' is not a number of decimals from 0 to 6.";
                    return false;
                }
                spec = new TransformSpec(name, argument, null);
                return true;
            }
            if (argument == null)
            {
                error = "The transform 'currency' needs a three-letter upper-case code, as in currency:USD.";
                return false;
            }
            if (!IsCurrencyCode(argument))
            {
                error = "The currency code '" + argument + "' is not three upper-case letters.";
                return false;
            }
            spec = new TransformSpec(name, argument, null);
            return true;
        }

        /// <summary>Applies a transform to the values a path reached.</summary>
        /// <param name="spec">The transform to apply. Not null.</param>
        /// <param name="values">The values the path reached, in document order. Not null.</param>
        /// <param name="programData">The document, so a <c>percent</c> can resolve its denominator.</param>
        /// <returns>The text the transform wrote, or why it wrote none.</returns>
        /// <exception cref="ArgumentNullException">The transform or the value list is null.</exception>
        public static TransformOutcome Apply(
            TransformSpec spec,
            IReadOnlyList<JsonElement> values,
            JsonElement programData)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }
            if (string.Equals(spec.Name, "sum", StringComparison.Ordinal))
            {
                List<decimal> numbers;
                if (!TryReadNumbers(values, out numbers))
                {
                    return TypeMismatch("The transform 'sum' reads numbers, and at least one value is not a number.");
                }
                decimal sum = 0m;
                for (int i = 0; i < numbers.Count; i++)
                {
                    sum = sum + numbers[i];
                }
                return Value(Number(sum));
            }
            if (string.Equals(spec.Name, "average", StringComparison.Ordinal))
            {
                List<decimal> numbers;
                if (!TryReadNumbers(values, out numbers))
                {
                    return TypeMismatch("The transform 'average' reads numbers, and at least one value is not a number.");
                }
                if (numbers.Count == 0)
                {
                    return NoValue("The transform 'average' has no values to average.");
                }
                decimal sum = 0m;
                for (int i = 0; i < numbers.Count; i++)
                {
                    sum = sum + numbers[i];
                }
                return Value(Number(sum / numbers.Count));
            }
            if (string.Equals(spec.Name, "count", StringComparison.Ordinal))
            {
                int count = 0;
                for (int i = 0; i < values.Count; i++)
                {
                    if (values[i].ValueKind == JsonValueKind.Array)
                    {
                        count = count + values[i].GetArrayLength();
                    }
                    else
                    {
                        count++;
                    }
                }
                return Value(count.ToString(CultureInfo.InvariantCulture));
            }
            if (string.Equals(spec.Name, "percent", StringComparison.Ordinal))
            {
                List<decimal> parts;
                if (!TryReadNumbers(values, out parts))
                {
                    return TypeMismatch("The transform 'percent' reads numbers, and at least one value is not a number.");
                }
                DataPath? denominatorPath = spec.ArgumentPath;
                if (denominatorPath == null)
                {
                    if (parts.Count != 1)
                    {
                        return TypeMismatch("The transform 'percent' without a denominator reads one value, and it was given "
                            + parts.Count.ToString(CultureInfo.InvariantCulture) + ".");
                    }
                    return Value(parts[0].ToString("0.#", CultureInfo.InvariantCulture) + "%");
                }
                PathResult denominator = PathResolver.Resolve(denominatorPath, programData);
                if (!denominator.found)
                {
                    return NoValue("The percent denominator '" + denominatorPath + "' reaches no value.");
                }
                List<decimal> whole;
                if (!TryReadNumbers(denominator.Values, out whole))
                {
                    return TypeMismatch("The transform 'percent' reads numbers, and the denominator is not a number.");
                }
                decimal partSum = 0m;
                for (int i = 0; i < parts.Count; i++)
                {
                    partSum = partSum + parts[i];
                }
                decimal wholeSum = 0m;
                for (int i = 0; i < whole.Count; i++)
                {
                    wholeSum = wholeSum + whole[i];
                }
                if (wholeSum == 0m)
                {
                    return NoValue("The percent denominator sums to zero.");
                }
                decimal percentage = decimal.Round(
                    partSum / wholeSum * 100m,
                    1,
                    MidpointRounding.AwayFromZero);
                return Value(Number(percentage));
            }
            if (string.Equals(spec.Name, "join", StringComparison.Ordinal))
            {
                string separator = ", ";
                if (spec.Argument != null)
                {
                    separator = spec.Argument;
                }
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < values.Count; i++)
                {
                    string? part = PathResolver.StringForm(values[i]);
                    if (part == null)
                    {
                        return TypeMismatch("The transform 'join' reads text, numbers and booleans, and a value is an object or an array.");
                    }
                    if (i > 0)
                    {
                        builder.Append(separator);
                    }
                    builder.Append(part);
                }
                return Value(builder.ToString());
            }
            if (string.Equals(spec.Name, "date-format", StringComparison.Ordinal))
            {
                if (values.Count != 1)
                {
                    return TypeMismatch("The transform 'date-format' reads one value, and it was given "
                        + values.Count.ToString(CultureInfo.InvariantCulture) + ".");
                }
                string? iso = PathResolver.StringForm(values[0]);
                if (iso == null)
                {
                    return TypeMismatch("The transform 'date-format' reads an ISO date string.");
                }
                DateTime date;
                if (!DateTime.TryParseExact(
                        iso,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out date))
                {
                    return TypeMismatch("The transform 'date-format' reads an ISO date such as 2026-01-15, and the value '" + iso + "' is not one.");
                }
                string format = "yyyy-MM-dd";
                if (spec.Argument != null)
                {
                    format = spec.Argument;
                }
                return Value(date.ToString(format, CultureInfo.InvariantCulture));
            }
            if (string.Equals(spec.Name, "round", StringComparison.Ordinal))
            {
                if (values.Count != 1)
                {
                    return TypeMismatch("The transform 'round' reads one value, and it was given "
                        + values.Count.ToString(CultureInfo.InvariantCulture) + ".");
                }
                decimal number;
                if (!TryReadNumber(values[0], out number))
                {
                    return TypeMismatch("The transform 'round' reads a number.");
                }
                int decimals = ReadDecimals(spec.Argument);
                return Value(Number(decimal.Round(number, decimals, MidpointRounding.AwayFromZero)));
            }
            if (string.Equals(spec.Name, "currency", StringComparison.Ordinal))
            {
                if (values.Count != 1)
                {
                    return TypeMismatch("The transform 'currency' reads one value, and it was given "
                        + values.Count.ToString(CultureInfo.InvariantCulture) + ".");
                }
                decimal number;
                if (!TryReadNumber(values[0], out number))
                {
                    return TypeMismatch("The transform 'currency' reads a number.");
                }
                string? code = spec.Argument;
                if (code == null)
                {
                    return TypeMismatch("The transform 'currency' needs a three-letter upper-case code.");
                }
                return Value(number.ToString("N2", CultureInfo.InvariantCulture) + " " + code);
            }
            return TypeMismatch("The transform '" + spec.Name + "' is not one of the transforms.");
        }

        private static bool IsNameKnown(string name)
        {
            for (int i = 0; i < Known.Length; i++)
            {
                if (string.Equals(Known[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool TryReadNumbers(IReadOnlyList<JsonElement> values, out List<decimal> numbers)
        {
            numbers = new List<decimal>();
            for (int i = 0; i < values.Count; i++)
            {
                decimal number;
                if (!TryReadNumber(values[i], out number))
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

        private static int ReadDecimals(string? argument)
        {
            if (argument == null)
            {
                return 0;
            }
            int decimals;
            if (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out decimals))
            {
                return 0;
            }
            return decimals;
        }

        private static bool IsCurrencyCode(string argument)
        {
            if (argument.Length != 3)
            {
                return false;
            }
            for (int i = 0; i < argument.Length; i++)
            {
                if (argument[i] < 'A' || argument[i] > 'Z')
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsDateFormat(string format)
        {
            if (format.Length == 0)
            {
                return false;
            }
            int position = 0;
            while (position < format.Length)
            {
                bool token = false;
                for (int i = 0; i < DateTokens.Length; i++)
                {
                    string candidate = DateTokens[i];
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
                if (DateLiterals.IndexOf(format[position]) < 0)
                {
                    return false;
                }
                position++;
            }
            return true;
        }

        private static string Number(decimal number)
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }

        private static TransformOutcome Value(string text)
        {
            return new TransformOutcome(TransformStatus.Value, text, null);
        }

        private static TransformOutcome NoValue(string message)
        {
            return new TransformOutcome(TransformStatus.NoValue, null, message);
        }

        private static TransformOutcome TypeMismatch(string message)
        {
            return new TransformOutcome(TransformStatus.TypeMismatch, null, message);
        }
    }
}
