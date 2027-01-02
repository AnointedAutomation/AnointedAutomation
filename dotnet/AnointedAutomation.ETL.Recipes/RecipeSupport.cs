// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Shared, deterministic helpers used by the built-in recipe implementations.
    /// </summary>
    internal static class RecipeSupport
    {
        /// <summary>The canonical column name for a currency code.</summary>
        public const string CurrencyColumn = "currency";

        /// <summary>The prefix used in manifest messages for an output id.</summary>
        public const string OutputLabel = "Output '";

        /// <summary>The canonical column name for a SKU.</summary>
        public const string SkuColumn = "sku";

        /// <summary>
        /// Builds one output row that carries exactly the columns declared by the output.
        /// </summary>
        /// <param name="columns">The output columns in declaration order.</param>
        /// <param name="values">The available values keyed by column name.</param>
        /// <returns>The row with every declared column present.</returns>
        /// <exception cref="InvalidOperationException">A declared column has no value.</exception>
        public static IReadOnlyDictionary<string, object?> CreateRow(
            IReadOnlyList<string> columns,
            IReadOnlyDictionary<string, object?> values)
        {
            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            Dictionary<string, object?> row = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (int index = 0; index < columns.Count; index++)
            {
                string column = columns[index];
                if (!values.TryGetValue(column, out object? value))
                {
                    throw new InvalidOperationException("The value for output column '" + column + "' is missing.");
                }

                row[column] = value;
            }

            return row;
        }

        /// <summary>
        /// Renders a decimal value with the invariant culture without trailing zeros.
        /// </summary>
        /// <param name="value">The decimal value.</param>
        /// <returns>The invariant text.</returns>
        public static string FormatDecimal(decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Renders a money or percentage value with two invariant decimal places.
        /// </summary>
        /// <param name="value">The decimal value.</param>
        /// <returns>The invariant text with two decimal places.</returns>
        public static string FormatMoney(decimal value)
        {
            return value.ToString("F2", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Returns true when the value is a three-letter upper-case ASCII currency code.
        /// </summary>
        /// <param name="currency">The value to check.</param>
        /// <returns>True when the value is a valid currency code.</returns>
        public static bool IsCurrency(string currency)
        {
            if (currency.Length != 3)
            {
                return false;
            }

            for (int index = 0; index < currency.Length; index++)
            {
                char character = currency[index];
                if (character < 'A' || character > 'Z')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Normalizes an email address for matching: trimmed and lower-case invariant.
        /// </summary>
        /// <param name="value">The raw email value, or null.</param>
        /// <returns>The normalized email or an empty string when blank.</returns>
        public static string NormalizeEmail(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return value.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Normalizes a key such as a SKU, invoice id or currency: trimmed and upper-case invariant.
        /// </summary>
        /// <param name="value">The raw value, or null.</param>
        /// <returns>The normalized key or an empty string when blank.</returns>
        public static string NormalizeKey(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return value.Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Normalizes a phone number to its digits only.
        /// </summary>
        /// <param name="value">The raw phone value, or null.</param>
        /// <returns>The digits or an empty string when there are none.</returns>
        public static string NormalizePhone(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder(value.Length);
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                if (char.IsDigit(character))
                {
                    builder.Append(character);
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Verifies that an input table carries every required canonical column.
        /// </summary>
        /// <param name="table">The input table.</param>
        /// <param name="inputId">The input id used in messages.</param>
        /// <param name="columns">The required canonical column names.</param>
        /// <exception cref="RecipeInputException">A required column is missing.</exception>
        public static void RequireColumns(Table table, string inputId, params string[] columns)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            for (int index = 0; index < columns.Length; index++)
            {
                string column = columns[index];
                if (!ContainsColumn(table, column))
                {
                    throw new RecipeInputException("The input '" + inputId + "' is missing the required column '" + column + "'.");
                }
            }
        }

        /// <summary>
        /// Gets a required input table by id with the recipe's standard failure code.
        /// </summary>
        /// <param name="context">The execution context.</param>
        /// <param name="inputId">The input id.</param>
        /// <returns>The table.</returns>
        /// <exception cref="RecipeInputException">The input is missing from the context.</exception>
        public static Table RequireInput(RecipeExecutionContext context, string inputId)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (!context.Inputs.TryGetValue(inputId, out Table? table))
            {
                throw new RecipeInputException("The recipe '" + context.Spec.Id + "' needs the input '" + inputId + "'.");
            }

            return table;
        }

        /// <summary>
        /// Gets a required output declaration by id.
        /// </summary>
        /// <param name="context">The execution context.</param>
        /// <param name="outputId">The output id.</param>
        /// <returns>The output declaration.</returns>
        /// <exception cref="RecipeInputException">The output is missing from the spec.</exception>
        public static RecipeOutput RequireOutput(RecipeExecutionContext context, string outputId)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            for (int index = 0; index < context.Spec.Outputs.Count; index++)
            {
                RecipeOutput output = context.Spec.Outputs[index];
                if (string.Equals(output.Id, outputId, StringComparison.Ordinal))
                {
                    return output;
                }
            }

            throw new RecipeInputException("The recipe '" + context.Spec.Id + "' needs the output '" + outputId + "'.");
        }

        /// <summary>
        /// Gets the sorted keys of a dictionary in ordinal order.
        /// </summary>
        /// <typeparam name="T">The dictionary value type.</typeparam>
        /// <param name="values">The dictionary.</param>
        /// <returns>The sorted keys.</returns>
        public static string[] SortedKeys<T>(IReadOnlyDictionary<string, T> values)
        {
            string[] keys = new string[values.Count];
            int index = 0;
            foreach (string key in values.Keys)
            {
                keys[index] = key;
                index++;
            }

            Array.Sort(keys, StringComparer.Ordinal);
            return keys;
        }

        private static bool ContainsColumn(Table table, string column)
        {
            for (int index = 0; index < table.Columns.Count; index++)
            {
                if (string.Equals(table.Columns[index], column, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
