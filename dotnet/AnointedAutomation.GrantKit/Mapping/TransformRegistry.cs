// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The names a template field transform can use, and what each one writes. A loader rejects any other name, so a
    /// typo fails before a report is written. Every transform writes invariant text, so the same data gives the same
    /// bytes on every machine.
    /// </summary>
    public static class TransformRegistry
    {
        private const string CurrencyTransform = "currency";
        private const string DateFormatTransform = "date-format";
        private const string RoundTransform = "round";
        private const string TransformPrefix = "The transform '";

        private static readonly string[] Names =
        {
            "sum",
            "count",
            "average",
            "percent",
            "join",
            DateFormatTransform,
            RoundTransform,
            CurrencyTransform,
        };

        /// <summary>
        /// Runs one parsed transform over the values a path resolved. Missing data is
        /// <see cref="TransformStatus.NoValue"/> and a value of the wrong shape is
        /// <see cref="TransformStatus.TypeMismatch"/> with a plain message, so the mapper turns it into a
        /// <see cref="FindingCodes.TypeMismatch"/> finding instead of an exception.
        /// </summary>
        /// <param name="spec">The parsed transform. Not null.</param>
        /// <param name="values">
        /// The resolved values. Not null. One array value is read as its items, so a path that names the list
        /// itself and a path that selects every item (<c>[*]</c>) run the same transform over the same values.
        /// </param>
        /// <param name="programData">The program data root, which a percent reads its denominator from.</param>
        /// <returns>The outcome: the text, no value, or a type mismatch.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="spec"/> or <paramref name="values"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="spec"/> names a transform the kit does not know.</exception>
        public static TransformOutcome Apply(TransformSpec spec, IReadOnlyList<JsonElement> values, JsonElement programData)
        {
            ArgumentNullException.ThrowIfNull(spec);
            ArgumentNullException.ThrowIfNull(values);

            values = Expanded(values);
            if (string.Equals(spec.Name, "sum", StringComparison.Ordinal))
            {
                return Sum(values);
            }
            if (string.Equals(spec.Name, "count", StringComparison.Ordinal))
            {
                return Count(values);
            }
            if (string.Equals(spec.Name, "average", StringComparison.Ordinal))
            {
                return Average(values);
            }
            if (string.Equals(spec.Name, "percent", StringComparison.Ordinal))
            {
                return Percent(values, spec, programData);
            }
            if (string.Equals(spec.Name, "join", StringComparison.Ordinal))
            {
                return Join(values, RequiredArgument(spec, "a separator"));
            }
            if (string.Equals(spec.Name, DateFormatTransform, StringComparison.Ordinal))
            {
                return DateFormat(values, RequiredArgument(spec, "a .NET date format"));
            }
            if (string.Equals(spec.Name, RoundTransform, StringComparison.Ordinal))
            {
                return Round(values, RequiredArgument(spec, "a digit count"));
            }
            if (string.Equals(spec.Name, CurrencyTransform, StringComparison.Ordinal))
            {
                return Currency(values, RequiredArgument(spec, "an ISO 4217 code"));
            }

            throw new ArgumentException("Transform '" + spec.Name + "' is not one the kit knows.", nameof(spec));
        }

        /// <summary>Tells whether a transform name is one the kit knows.</summary>
        /// <param name="name">The transform name, for example <c>sum</c>. Not null.</param>
        /// <returns>True when the name is known. The check is ordinal and case sensitive.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public static bool IsKnown(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            for (int i = 0; i < Names.Length; i++)
            {
                if (string.Equals(Names[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Parses the text of one transform, <c>name</c> or <c>name:argument</c>. An unknown name, a missing argument,
        /// an argument where the transform takes none, and a bad argument all fail here, before a report is written.
        /// </summary>
        /// <param name="text">The transform text. Not null.</param>
        /// <returns>The parsed transform.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="ArgumentException">The text is not a transform the kit can run.</exception>
        public static TransformSpec Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            TransformSpec? spec;
            string? error;
            if (TryParse(text, out spec, out error) && spec != null)
            {
                return spec;
            }

            string message = TransformPrefix + text + "' is not valid.";
            if (error != null)
            {
                message = message + " " + error;
            }

            throw new ArgumentException(message, nameof(text));
        }

        /// <summary>
        /// Tries to parse one transform without throwing, so a loader can report the problem with its file position.
        /// </summary>
        /// <param name="text">The transform text, or null.</param>
        /// <param name="spec">The transform when the text is valid.</param>
        /// <param name="error">What is wrong, when the text is not valid.</param>
        /// <returns>True when the text is a transform the kit can run.</returns>
        internal static bool TryParse(string? text, out TransformSpec? spec, out string? error)
        {
            spec = null;
            error = null;
            if (text == null)
            {
                error = "A transform is not null.";
                return false;
            }
            if (text.Length == 0)
            {
                error = "A transform is not blank.";
                return false;
            }

            int colon = text.IndexOf(':');
            string name = colon < 0 ? text : text.Substring(0, colon);
            string? argument = colon < 0 ? null : text.Substring(colon + 1);
            if (!IsKnown(name))
            {
                error = "The kit does not know a transform named '" + name + "'.";
                return false;
            }

            if (string.Equals(name, "sum", StringComparison.Ordinal)
                || string.Equals(name, "count", StringComparison.Ordinal)
                || string.Equals(name, "average", StringComparison.Ordinal))
            {
                if (argument != null)
                {
                    error = TransformPrefix + name + "' takes no argument, not '" + argument + "'.";
                    return false;
                }

                spec = new TransformSpec(name, null, null);
                return true;
            }

            return TryParseFormat(name, argument, out spec, out error);
        }

        private static TransformOutcome Average(IReadOnlyList<JsonElement> values)
        {
            if (values.Count == 0)
            {
                return NoValue("There are no values to average.");
            }

            decimal total;
            string? message;
            if (!TrySumOf(values, out total, out message))
            {
                return TypeMismatch(message);
            }

            decimal count = values.Count;
            return Value(FormatNumber(total / count));
        }

        private static TransformOutcome Count(IReadOnlyList<JsonElement> values)
        {
            return Value(values.Count.ToString(CultureInfo.InvariantCulture));
        }

        private static TransformOutcome Currency(IReadOnlyList<JsonElement> values, string code)
        {
            if (values.Count == 0)
            {
                return NoValue("There is no amount to write.");
            }
            if (values.Count > 1)
            {
                return TypeMismatch(SingleValueMessage(CurrencyTransform, values.Count));
            }

            decimal number;
            if (!TryDecimalValue(values[0], out number))
            {
                return TypeMismatch("The transform 'currency' needs a number.");
            }

            decimal rounded = decimal.Round(number, 2, MidpointRounding.AwayFromZero);
            return Value(rounded.ToString("N2", CultureInfo.InvariantCulture) + " " + code);
        }

        private static TransformOutcome DateFormat(IReadOnlyList<JsonElement> values, string format)
        {
            if (values.Count == 0)
            {
                return NoValue("There is no date to format.");
            }
            if (values.Count > 1)
            {
                return TypeMismatch(SingleValueMessage(DateFormatTransform, values.Count));
            }
            if (values[0].ValueKind != JsonValueKind.String)
            {
                return TypeMismatch("The transform 'date-format' needs a date written as text.");
            }

            string? text = values[0].GetString();
            if (text == null)
            {
                return TypeMismatch("The transform 'date-format' needs a date written as text.");
            }

            DateTime date;
            bool parsed = DateTime.TryParseExact(
                text,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
            if (!parsed)
            {
                return TypeMismatch("The transform 'date-format' needs an ISO date (yyyy-MM-dd), not '" + text + "'.");
            }

            return Value(date.ToString(format, CultureInfo.InvariantCulture));
        }

        private static IReadOnlyList<JsonElement> Expanded(IReadOnlyList<JsonElement> values)
        {
            if (values.Count == 1 && values[0].ValueKind == JsonValueKind.Array)
            {
                List<JsonElement> items = new List<JsonElement>();
                foreach (JsonElement item in values[0].EnumerateArray())
                {
                    items.Add(item);
                }

                return items.AsReadOnly();
            }

            return values;
        }

        private static string FormatNumber(decimal value)
        {
            return value.ToString("0.############################", CultureInfo.InvariantCulture);
        }

        private static bool IsCurrencyCode(string? code)
        {
            if (code == null || code.Length != 3)
            {
                return false;
            }

            for (int i = 0; i < code.Length; i++)
            {
                if (code[i] < 'A' || code[i] > 'Z')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsDigitText(string? text)
        {
            if (text == null || text.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                {
                    return false;
                }
            }

            return true;
        }

        private static TransformOutcome Join(IReadOnlyList<JsonElement> values, string separator)
        {
            if (values.Count == 0)
            {
                return NoValue("There are no values to join.");
            }

            List<string> items = new List<string>(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                string? text = PlainText(values[i]);
                if (text == null)
                {
                    return TypeMismatch("The transform 'join' needs plain values, but one value is an object or an array.");
                }

                items.Add(text);
            }

            return Value(string.Join(separator, items));
        }

        private static TransformOutcome NoValue(string message)
        {
            return new TransformOutcome(TransformStatus.NoValue, null, message);
        }

        private static TransformOutcome Percent(
            IReadOnlyList<JsonElement> values,
            TransformSpec spec,
            JsonElement programData)
        {
            if (values.Count == 0)
            {
                return NoValue("There are no values to divide.");
            }

            decimal numerator;
            string? message;
            if (!TrySumOf(values, out numerator, out message))
            {
                return TypeMismatch(message);
            }

            DataPath? path = spec.ArgumentPath;
            if (path == null)
            {
                return TypeMismatch("The transform 'percent' has no denominator path.");
            }

            PathResult denominator = PathResolver.Resolve(path, programData);
            IReadOnlyList<JsonElement> denominatorValues = Expanded(denominator.Values);
            if (!denominator.found || denominatorValues.Count == 0)
            {
                return NoValue("The denominator path '" + path + "' found no value.");
            }

            decimal total;
            if (!TrySumOf(denominatorValues, out total, out message))
            {
                return TypeMismatch(message);
            }
            if (total == 0m)
            {
                return NoValue("The denominator path '" + path + "' adds up to 0, so there is no percentage.");
            }

            decimal ratio = numerator / total;
            if (Math.Abs(ratio) > decimal.MaxValue / 100m)
            {
                return TypeMismatch("The percentage is past the decimal range.");
            }

            decimal share = decimal.Round(ratio * 100m, 1, MidpointRounding.AwayFromZero);
            return Value(share.ToString("0.0", CultureInfo.InvariantCulture));
        }

        private static string? PlainText(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                return element.GetString();
            }
            if (element.ValueKind == JsonValueKind.Number
                || element.ValueKind == JsonValueKind.True
                || element.ValueKind == JsonValueKind.False)
            {
                return element.GetRawText();
            }

            return null;
        }

        private static string RequiredArgument(TransformSpec spec, string what)
        {
            string? argument = spec.Argument;
            if (argument == null)
            {
                throw new ArgumentException(
                    TransformPrefix + spec.Name + "' needs " + what + " after a colon.",
                    nameof(spec));
            }

            return argument;
        }

        private static TransformOutcome Round(IReadOnlyList<JsonElement> values, string digits)
        {
            if (values.Count == 0)
            {
                return NoValue("There is no number to round.");
            }
            if (values.Count > 1)
            {
                return TypeMismatch(SingleValueMessage(RoundTransform, values.Count));
            }

            decimal number;
            if (!TryDecimalValue(values[0], out number))
            {
                return TypeMismatch("The transform 'round' needs a number.");
            }

            int places;
            if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out places))
            {
                return TypeMismatch("The transform 'round' needs 0 to 6 digits.");
            }

            decimal rounded = decimal.Round(number, places, MidpointRounding.AwayFromZero);
            return Value(FormatNumber(rounded));
        }

        private static string Shown(string? argument)
        {
            if (argument == null)
            {
                return "nothing";
            }

            return argument;
        }

        private static string SingleValueMessage(string name, int count)
        {
            return TransformPrefix + name + "' needs exactly one value, not "
                + count.ToString(CultureInfo.InvariantCulture) + ".";
        }

        private static TransformOutcome Sum(IReadOnlyList<JsonElement> values)
        {
            if (values.Count == 0)
            {
                return NoValue("There are no values to add.");
            }

            decimal total;
            string? message;
            if (!TrySumOf(values, out total, out message))
            {
                return TypeMismatch(message);
            }

            return Value(FormatNumber(total));
        }

        private static bool TryAdd(decimal total, decimal number, out decimal sum)
        {
            sum = total;
            if (number > 0m && total > decimal.MaxValue - number)
            {
                return false;
            }
            if (number < 0m && total < decimal.MinValue - number)
            {
                return false;
            }

            sum = total + number;
            return true;
        }

        private static bool TryDecimalValue(JsonElement element, out decimal number)
        {
            number = 0m;
            if (element.ValueKind != JsonValueKind.Number)
            {
                return false;
            }

            return element.TryGetDecimal(out number);
        }

        private static bool TryParseFormat(string name, string? argument, out TransformSpec? spec, out string? error)
        {
            error = null;
            spec = null;
            if (string.Equals(name, "join", StringComparison.Ordinal))
            {
                if (argument == null)
                {
                    error = "The transform 'join' needs a separator after a colon.";
                    return false;
                }

                spec = new TransformSpec(name, argument, null);
                return true;
            }

            if (string.Equals(name, DateFormatTransform, StringComparison.Ordinal))
            {
                if (argument == null || argument.Length == 0)
                {
                    error = "The transform 'date-format' needs a .NET date format after a colon.";
                    return false;
                }

                spec = new TransformSpec(name, argument, null);
                return true;
            }
            return TryParseNumeric(name, argument, out spec, out error);
        }

        private static bool TryParseNumeric(string name, string? argument, out TransformSpec? spec, out string? error)
        {
            error = null;
            spec = null;
            if (string.Equals(name, RoundTransform, StringComparison.Ordinal))
            {
                if (!IsDigitText(argument))
                {
                    error = "The transform 'round' needs 0 to 6 digits after a colon, not '"
                        + Shown(argument) + "'.";
                    return false;
                }

                int digits;
                if (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out digits)
                    || digits > 6)
                {
                    error = "The transform 'round' needs 0 to 6 digits after a colon, not '"
                        + argument + "'.";
                    return false;
                }

                spec = new TransformSpec(name, argument, null);
                return true;
            }

            if (string.Equals(name, CurrencyTransform, StringComparison.Ordinal))
            {
                if (!IsCurrencyCode(argument))
                {
                    error = "The transform 'currency' needs a three-letter upper-case ISO 4217 code after a colon, not '"
                        + Shown(argument) + "'.";
                    return false;
                }

                spec = new TransformSpec(name, argument, null);
                return true;
            }
            return TryParsePercent(name, argument, out spec, out error);
        }

        private static bool TryParsePercent(string name, string? argument, out TransformSpec? spec, out string? error)
        {
            error = null;
            spec = null;
            DataPath? path;
            string? pathError = null;
            if (argument == null
                || argument.Length == 0
                || !DataPath.TryParse(argument, out path, out pathError)
                || path == null)
            {
                error = "The transform 'percent' needs a path after a colon.";
                if (pathError != null)
                {
                    error = error + " " + pathError;
                }

                return false;
            }

            spec = new TransformSpec(name, argument, path);
            return true;
        }

        private static bool TrySumOf(IReadOnlyList<JsonElement> values, out decimal total, out string message)
        {
            total = 0m;
            message = string.Empty;
            for (int i = 0; i < values.Count; i++)
            {
                decimal number;
                if (!TryDecimalValue(values[i], out number))
                {
                    message = "A transform that adds needs numbers, but one value is not a number.";
                    return false;
                }
                if (!TryAdd(total, number, out total))
                {
                    message = "The total is past the decimal range.";
                    return false;
                }
            }

            return true;
        }

        private static TransformOutcome TypeMismatch(string message)
        {
            return new TransformOutcome(TransformStatus.TypeMismatch, null, message);
        }

        private static TransformOutcome Value(string text)
        {
            return new TransformOutcome(TransformStatus.Value, text, null);
        }

    }
}
