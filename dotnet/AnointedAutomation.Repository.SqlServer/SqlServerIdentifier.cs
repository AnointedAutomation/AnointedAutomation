// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Quotes SQL Server identifiers so schema, table and column names are treated as delimited identifiers
    /// and never interpolated as raw text. Reserved words and nested schemas are supported.
    /// </summary>
    public static class SqlServerIdentifier
    {
        private const char Close = ']';
        private const char Open = '[';

        /// <summary>
        /// Quotes a single identifier, doubling any embedded close bracket.
        /// </summary>
        /// <param name="identifier">The identifier to quote, for example <c>Order</c> or <c>Order;Drop</c>.</param>
        /// <returns>The quoted identifier, for example <c>[Order]</c> or <c>[Order;Drop]]</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="identifier"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="identifier"/> is empty or whitespace.</exception>
        public static string Quote(string identifier)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
            return Open + identifier.Replace(Close.ToString(), Close.ToString() + Close.ToString()) + Close;
        }

        /// <summary>
        /// Quotes a schema-qualified object name, for example <c>[dbo].[Orders]</c>.
        /// </summary>
        /// <param name="schema">The schema name, or null to quote only the object.</param>
        /// <param name="name">The object name.</param>
        /// <returns>The quoted schema-qualified name.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
        public static string QuoteSchemaObject(string? schema, string name)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (string.IsNullOrWhiteSpace(schema))
            {
                return Quote(name);
            }

            return Quote(schema) + "." + Quote(name);
        }

        /// <summary>
        /// Quotes an object name in the default <c>dbo</c> schema.
        /// </summary>
        /// <param name="name">The object name.</param>
        /// <returns>The quoted schema-qualified name.</returns>
        public static string QuoteSchemaObject(string name) =>
            QuoteSchemaObject("dbo", name);
    }
}
