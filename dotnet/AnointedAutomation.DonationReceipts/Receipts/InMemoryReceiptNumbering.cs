// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Threading;
using AnointedAutomation.DonationReceipts.Abstractions;

namespace AnointedAutomation.DonationReceipts.Receipts
{
    /// <summary>
    /// A receipt numbering that keeps its counter in memory: the prefix followed by the number padded to six digits,
    /// for example <c>R-000001</c>. It is thread safe, so concurrent builds sharing one instance each get a distinct
    /// number. The kit ships no storage backend, so this suits tests and one process run; a caller that must never
    /// reuse a number across restarts keeps its own <see cref="IReceiptNumbering"/>.
    /// </summary>
    public sealed class InMemoryReceiptNumbering : IReceiptNumbering
    {
        private readonly string _prefix;
        private long _next;

        /// <summary>Creates the numbering.</summary>
        /// <param name="prefix">The text before the number, for example <c>R-</c>. Not null.</param>
        /// <param name="start">The first number to hand out. Not negative.</param>
        /// <exception cref="ArgumentNullException"><paramref name="prefix"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="start"/> is negative.</exception>
        public InMemoryReceiptNumbering(string prefix, long start)
        {
            if (prefix == null)
            {
                throw new ArgumentNullException(nameof(prefix));
            }
            if (start < 0L)
            {
                throw new ArgumentException("The first receipt number must not be negative.", nameof(start));
            }
            _prefix = prefix;
            _next = start;
        }

        /// <summary>The next receipt number, then advances the counter by one. Safe to call from several threads.</summary>
        /// <returns>The prefix followed by the zero-padded number.</returns>
        public string Next()
        {
            long number = Interlocked.Increment(ref _next) - 1L;
            return _prefix + number.ToString("D6", CultureInfo.InvariantCulture);
        }
    }
}
