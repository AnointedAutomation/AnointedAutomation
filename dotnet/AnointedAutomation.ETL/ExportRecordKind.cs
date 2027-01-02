// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;


namespace AnointedAutomation.ETL
{
    /// <summary>The neutral record kinds that export source readers produce.</summary>
    public enum ExportRecordKind
    {
        /// <summary>The kind was not determined.</summary>
        Unknown = 0,
        /// <summary>A sale or money movement from a payment processor.</summary>
        Payment = 1,
        /// <summary>A fee charged by a payment processor or account.</summary>
        Fee = 2,
        /// <summary>A refund returned to a customer.</summary>
        Refund = 3,
        /// <summary>A payout batch from a payment processor or marketplace.</summary>
        Payout = 4,
        /// <summary>A deposit into a bank account or bookkeeping account.</summary>
        Deposit = 5,
        /// <summary>An invoice issued by a bookkeeping tool.</summary>
        Invoice = 6
    }

}
