// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Payments.Reconciliation
{
    /// <summary>
    /// The provider-neutral state a payment status source reports for one attempt.
    /// </summary>
    public enum ProviderPaymentState
    {
        /// <summary>
        /// The provider gave no usable answer; the record must not change.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The provider accepted the attempt and the payment is still in progress.
        /// </summary>
        Accepted = 1,

        /// <summary>
        /// The provider confirmed the payment.
        /// </summary>
        Succeeded = 2,

        /// <summary>
        /// The provider failed the attempt.
        /// </summary>
        Failed = 3
    }
}
