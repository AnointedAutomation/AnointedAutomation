// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts.Formatting;
using AnointedAutomation.DonationReceipts.Receipts;

namespace AnointedAutomation.DonationReceipts.Rules
{

    /// <summary>What the shared receipt rules decided for one gift.</summary>
    internal sealed class ReceiptRuleResult
    {
        /// <summary>Creates the result of the shared rules.</summary>
        /// <param name="path">Which rule path applies.</param>
        /// <param name="acknowledgment">Whether the IRS requires this acknowledgment.</param>
        /// <param name="statement">The exact goods-or-services statement.</param>
        /// <param name="nonCashDescription">The non-cash description, or null for a cash-type gift.</param>
        internal ReceiptRuleResult(ReceiptPath path, AcknowledgmentLevel acknowledgment, string statement, string? nonCashDescription)
        {
            Path = path;
            Acknowledgment = acknowledgment;
            Statement = statement;
            NonCashDescription = nonCashDescription;
        }

        /// <summary>Whether the IRS requires this acknowledgment.</summary>
        internal AcknowledgmentLevel Acknowledgment { get; }

        /// <summary>The non-cash description, or null for a cash-type gift.</summary>
        internal string? NonCashDescription { get; }

        /// <summary>Which rule path applies.</summary>
        internal ReceiptPath Path { get; }

        /// <summary>The exact goods-or-services statement.</summary>
        internal string Statement { get; }
    }
}
