// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Payments.Transactions
{
    /// <summary>
    /// One event that can move a <see cref="GatewayTransaction"/> to another state.
    /// </summary>
    public enum GatewayTransactionTrigger
    {
        /// <summary>
        /// The provider accepted the attempt and started processing it.
        /// </summary>
        ProviderAccepted = 1,

        /// <summary>
        /// The provider confirmed the payment.
        /// </summary>
        ProviderSucceeded = 2,

        /// <summary>
        /// The provider failed the payment.
        /// </summary>
        ProviderFailed = 3,

        /// <summary>
        /// The attempt passed its lifetime.
        /// </summary>
        Expire = 4,

        /// <summary>
        /// The attempt was cancelled locally.
        /// </summary>
        Cancel = 5,

        /// <summary>
        /// Part of the captured amount was refunded.
        /// </summary>
        RefundPartial = 6,

        /// <summary>
        /// The full captured amount was refunded.
        /// </summary>
        RefundFull = 7
    }
}
