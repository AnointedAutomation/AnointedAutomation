// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Objects.Billing
{

    /// <summary>
    /// Represents the status of a dispute.
    /// </summary>
    public enum DisputeStatus
    {
        /// <summary>
        /// Unknown or unspecified status.
        /// </summary>
        Unknown = 0,
        /// <summary>
        /// Dispute requires a response with evidence.
        /// </summary>
        NeedsResponse = 1,
        /// <summary>
        /// Dispute is under review by the payment network.
        /// </summary>
        UnderReview = 2,
        /// <summary>
        /// Dispute was won by the merchant.
        /// </summary>
        Won = 3,
        /// <summary>
        /// Dispute was lost by the merchant.
        /// </summary>
        Lost = 4,
        /// <summary>
        /// Dispute requires additional action or information.
        /// </summary>
        WarningNeedsResponse = 5,
        /// <summary>
        /// Warning is under review.
        /// </summary>
        WarningUnderReview = 6,
        /// <summary>
        /// Warning was closed in merchant's favor.
        /// </summary>
        WarningClosed = 7,
        /// <summary>
        /// Merchant accepted the dispute without contesting.
        /// </summary>
        ChargeRefunded = 8
    }
}
