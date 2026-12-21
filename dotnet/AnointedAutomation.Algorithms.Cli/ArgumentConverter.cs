// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Numerics;

namespace AnointedAutomation.Algorithms.Cli
{
    /// <summary>
    /// Turns a command-line argument into the type an algorithm parameter expects, with the invariant culture so a
    /// dot is always the decimal point.
    /// </summary>
    internal static class ArgumentConverter
    {
        /// <summary>
        /// Converts one raw argument to the given type.
        /// </summary>
        /// <param name="raw">The text the user typed.</param>
        /// <param name="type">The parameter type: long, int, double, decimal, bool, string or int[].</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <returns>The typed value.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="FormatException">The text cannot be read as the type.</exception>
        /// <exception cref="InvalidOperationException">The type cannot cross a command line.</exception>
        internal static object Convert(string raw, Type type, string parameterName)
        {
            ArgumentNullException.ThrowIfNull(raw);
            ArgumentNullException.ThrowIfNull(type);
            ArgumentNullException.ThrowIfNull(parameterName);

            // A string is taken as it was typed, so a word that looks like a number stays a word.
            if (type == typeof(string))
            {
                return raw;
            }

            object? value = ParseValue(raw, type);
            if (value != null)
            {
                return value;
            }

            throw new FormatException(
                "argument '" + parameterName + "' must be " + TypeName(type) + ": got '" + raw + "'");
        }

        /// <summary>
        /// Names a type with its C# keyword, so the messages read like the code.
        /// </summary>
        /// <param name="type">The type to name.</param>
        /// <returns>The C# keyword, for example <c>long</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The type has no keyword this tool reads.</exception>
        internal static string TypeName(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);

            if (type == typeof(long))
            {
                return "long";
            }

            if (type == typeof(int))
            {
                return "int";
            }

            if (type == typeof(double))
            {
                return "double";
            }

            if (type == typeof(decimal))
            {
                return "decimal";
            }

            if (type == typeof(bool))
            {
                return "bool";
            }

            if (type == typeof(string))
            {
                return "string";
            }

            if (type == typeof(int[]))
            {
                return "int[]";
            }

            if (type.IsByRef && type.GetElementType() == typeof(int[]))
            {
                return "int[]";
            }

            throw new InvalidOperationException(
                "The type " + type.Name + " cannot cross a command line. Use long, int, double, decimal, bool, string or int[].");
        }

        /// <summary>
        /// Reads an int array written as <c>[a,b]</c>, where the commas separate whole numbers and no spaces are allowed.
        /// </summary>
        /// <param name="raw">The text the user typed, for example <c>[0,0]</c> or <c>[]</c>.</param>
        /// <returns>The numbers, or null when the text is not a bracketed list of whole numbers.</returns>
        private static int[]? ParseIntArray(string raw)
        {
            if (raw.Length < 2 || raw[0] != '[' || raw[raw.Length - 1] != ']')
            {
                return null;
            }

            if (raw.Length == 2)
            {
                return Array.Empty<int>();
            }

            string[] parts = raw.Substring(1, raw.Length - 2).Split(',');
            int[] numbers = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int number;
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                {
                    return null;
                }

                numbers[i] = number;
            }

            return numbers;
        }

        private static object? ParseNumber<T>(string raw, NumberStyles style) where T : struct, INumberBase<T>
        {
            return T.TryParse(raw, style, CultureInfo.InvariantCulture, out T value) ? value : null;
        }

        private static object? ParseValue(string raw, Type type)
        {
            if (type == typeof(long))
            {
                return ParseNumber<long>(raw, NumberStyles.Integer);
            }

            if (type == typeof(int))
            {
                return ParseNumber<int>(raw, NumberStyles.Integer);
            }

            if (type == typeof(double))
            {
                return ParseNumber<double>(raw, NumberStyles.Float);
            }

            if (type == typeof(decimal))
            {
                return ParseNumber<decimal>(raw, NumberStyles.Float);
            }

            if (type == typeof(bool))
            {
                return bool.TryParse(raw, out bool value) ? value : null;
            }

            if (type == typeof(int[]))
            {
                return ParseIntArray(raw);
            }

            throw new InvalidOperationException(
                "The type " + type.Name + " cannot cross a command line. Use long, int, double, decimal, bool, string or int[].");
        }
    }
}
