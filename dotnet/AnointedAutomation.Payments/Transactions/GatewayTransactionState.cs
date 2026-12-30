// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Transactions
{
    /// <summary>
    /// A provider-neutral state of one gateway payment attempt.
    /// </summary>
    public enum GatewayTransactionState
    {
        /// <summary>
        /// The attempt exists and the provider has not accepted it yet.
        /// </summary>
        Created = 1,

        /// <summary>
        /// The provider accepted the attempt and the payment is in progress.
        /// </summary>
        Pending = 2,

        /// <summary>
        /// The provider confirmed the payment. The attempt can still be refunded.
        /// </summary>
        Succeeded = 3,

        /// <summary>
        /// The provider failed the attempt. Terminal.
        /// </summary>
        Failed = 4,

        /// <summary>
        /// The attempt passed its lifetime before the provider confirmed or failed it. A later provider success
        /// still moves the attempt to <see cref="Succeeded"/>.
        /// </summary>
        Expired = 5,

        /// <summary>
        /// The attempt was cancelled locally. Terminal.
        /// </summary>
        Cancelled = 6,

        /// <summary>
        /// Part of the amount was refunded; the remainder can still be refunded.
        /// </summary>
        PartiallyRefunded = 7,

        /// <summary>
        /// The full amount was refunded. Terminal.
        /// </summary>
        Refunded = 8
    }
}
