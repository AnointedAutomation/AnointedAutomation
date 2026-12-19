// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// One record on one side of a reconciliation: a unique id, the key field values records are bucketed by, an
    /// ISO 4217 currency and a decimal amount.
    /// </summary>
    public sealed class ReconRecord
    {
        /// <summary>
        /// Creates a record. The key dictionary is copied, so a later change by the caller does not change this record.
        /// </summary>
        /// <param name="id">The id, unique among the records of its side.</param>
        /// <param name="keys">The key field values by field name; a record must carry a value for every key field the options name.</param>
        /// <param name="currency">The ISO 4217 currency code: three upper-case ASCII letters, for example <c>USD</c>.</param>
        /// <param name="amount">The amount in <paramref name="currency"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/>, <paramref name="keys"/> or <paramref name="currency"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty, <paramref name="currency"/> is not three upper-case ASCII letters, or a key field name is null or empty or a key value is null.</exception>
        public ReconRecord(string id, IReadOnlyDictionary<string, string> keys, string currency, decimal amount)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (id.Length == 0)
            {
                throw new ArgumentException("A record id cannot be empty.", nameof(id));
            }

            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            ValidateCurrency(currency);
            Dictionary<string, string> copy = CopyKeys(keys);

            Id = id;
            Keys = new ReadOnlyDictionary<string, string>(copy);
            Currency = currency;
            Amount = amount;
        }

        /// <summary>Gets the amount in <see cref="Currency"/>.</summary>
        public decimal Amount { get; }

        /// <summary>Gets the ISO 4217 currency code of <see cref="Amount"/>.</summary>
        public string Currency { get; }

        /// <summary>Gets the id, unique among the records of its side.</summary>
        public string Id { get; }

        /// <summary>Gets the key field values by field name, compared ordinally.</summary>
        public IReadOnlyDictionary<string, string> Keys { get; }

        /// <summary>
        /// Copies the key values, refusing a null or empty field name and a null value.
        /// </summary>
        /// <param name="keys">The key values to copy.</param>
        /// <returns>A mutable copy of the key values.</returns>
        /// <exception cref="ArgumentException">A key field name is null or empty, or a key value is null.</exception>
        private static Dictionary<string, string> CopyKeys(IReadOnlyDictionary<string, string> keys)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in keys)
            {
                if (pair.Key == null || pair.Key.Length == 0)
                {
                    throw new ArgumentException("A key field name cannot be null or empty.", nameof(keys));
                }

                if (pair.Value == null)
                {
                    throw new ArgumentException(
                        "The key field '" + pair.Key + "' has a null value; a record carries a value for every key it holds.",
                        nameof(keys));
                }

                copy[pair.Key] = pair.Value;
            }

            return copy;
        }

        /// <summary>
        /// Tells whether every character of a currency code is an upper-case ASCII letter.
        /// </summary>
        /// <param name="currency">The code to check; its length is three.</param>
        /// <returns>True when every character is between <c>A</c> and <c>Z</c>.</returns>
        private static bool IsUpperAscii(string currency)
        {
            for (int i = 0; i < currency.Length; i++)
            {
                char character = currency[i];
                if (character < 'A' || character > 'Z')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Checks that a currency code is three upper-case ASCII letters.
        /// </summary>
        /// <param name="currency">The currency code to check.</param>
        /// <exception cref="ArgumentNullException"><paramref name="currency"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="currency"/> is not three upper-case ASCII letters.</exception>
        private static void ValidateCurrency(string currency)
        {
            if (currency == null)
            {
                throw new ArgumentNullException(nameof(currency));
            }

            if (currency.Length != 3 || !IsUpperAscii(currency))
            {
                throw new ArgumentException(
                    "The currency '" + currency + "' is not an ISO 4217 code; it must be three upper-case ASCII letters.",
                    nameof(currency));
            }
        }
    }
}
