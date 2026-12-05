// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

namespace AnointedAutomation.Enums
{
    /// <summary>
    /// Defines the supported payment methods.
    /// </summary>
    public enum PaymentType : int
    {
        /// <summary>
        /// No payment type specified.
        /// </summary>
        None = 0,
        /// <summary>
        /// PayPal payment token.
        /// </summary>
        PayPalToken = 1,
        /// <summary>
        /// MasterCard credit card.
        /// </summary>
        MasterCard = 2,
        /// <summary>
        /// Visa credit card.
        /// </summary>
        Visa = 3,
        /// <summary>
        /// ACH (Automated Clearing House) bank transfer.
        /// </summary>
        ACH = 4
    }
}
