// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Receipts
{
    /// <summary>
    /// Everything <see cref="ReceiptBuilder"/> needs from the caller: the statement wording, the clock that supplies
    /// the issue date, the receipt numbering and the optional date the donor is likely to file by. Nothing here has a
    /// hidden default.
    /// </summary>
    public sealed class ReceiptOptions
    {
        /// <summary>Creates receipt options.</summary>
        /// <param name="texts">The statement texts to use for this receipt. Not null.</param>
        /// <param name="clock">The only source of the issue date. Not null.</param>
        /// <param name="numbering">Assigns the receipt number. Not null.</param>
        /// <param name="donorFilingDeadline">
        /// The date by which the donor is likely to file, when the caller knows it. Leave it null to switch the
        /// <c>receipt.timing</c> finding off, which is the default.
        /// </param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public ReceiptOptions(StatementTexts texts, IClock clock, IReceiptNumbering numbering, DateOnly? donorFilingDeadline)
        {
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            if (numbering == null)
            {
                throw new ArgumentNullException(nameof(numbering));
            }
            Texts = texts;
            Clock = clock;
            Numbering = numbering;
            DonorFilingDeadline = donorFilingDeadline;
        }

        /// <summary>The statement texts to use for this receipt.</summary>
        public StatementTexts Texts { get; }

        /// <summary>The only source of the issue date.</summary>
        public IClock Clock { get; }

        /// <summary>Assigns the receipt number.</summary>
        public IReceiptNumbering Numbering { get; }

        /// <summary>The donor's likely filing date, or null when the timing rule is off.</summary>
        public DateOnly? DonorFilingDeadline { get; }
    }
}
