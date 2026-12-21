// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Statements
{
    /// <summary>
    /// One donor's part of a year-end statement: the cash given, the part that is deductible and how many non-cash
    /// gifts were made. A non-cash gift has no dollar total, because only the donor values the property.
    /// </summary>
    public sealed class MemberTotals
    {
        /// <summary>Creates the totals of one member. The builder constructs it; a caller reads it.</summary>
        /// <param name="donorId">The donor these totals belong to.</param>
        /// <param name="cashTotalMinor">The cash given in integer minor units.</param>
        /// <param name="deductibleTotalMinor">The deductible part in integer minor units.</param>
        /// <param name="nonCashCount">How many non-cash gifts the donor made in the year.</param>
        internal MemberTotals(string donorId, long cashTotalMinor, long deductibleTotalMinor, int nonCashCount)
        {
            DonorId = donorId;
            CashTotalMinor = cashTotalMinor;
            DeductibleTotalMinor = deductibleTotalMinor;
            NonCashCount = nonCashCount;
        }

        /// <summary>The donor these totals belong to.</summary>
        public string DonorId { get; }

        /// <summary>The cash given in integer minor units.</summary>
        public long CashTotalMinor { get; }

        /// <summary>The part of the cash the donor may deduct in integer minor units.</summary>
        public long DeductibleTotalMinor { get; }

        /// <summary>How many non-cash gifts the donor made in the year.</summary>
        public int NonCashCount { get; }
    }
}
