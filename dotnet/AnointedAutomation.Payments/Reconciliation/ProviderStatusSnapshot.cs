// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Payments.Reconciliation
{
    /// <summary>
    /// The provider's answer about one payment attempt at the time of the query.
    /// </summary>
    /// <param name="state">The provider-neutral state.</param>
    /// <param name="externalReference">The provider's reference, or null when the provider did not return one.</param>
    /// <param name="amountPaid">The amount the provider reports as paid in minor units, or null when unknown.</param>
    /// <param name="currency">The ISO 4217 currency code the provider reports, or null when unknown.</param>
    /// <param name="failureCode">The provider failure code when the state is <see cref="ProviderPaymentState.Failed"/>, otherwise null.</param>
    public sealed class ProviderStatusSnapshot(
        ProviderPaymentState state,
        string? externalReference,
        long? amountPaid,
        string? currency,
        string? failureCode)
    {
        /// <summary>
        /// Gets the amount the provider reports as paid in minor units, or null when unknown.
        /// </summary>
        public long? AmountPaid { get; } = amountPaid;

        /// <summary>
        /// Gets the ISO 4217 currency code the provider reports, or null when unknown.
        /// </summary>
        public string? Currency { get; } = currency;

        /// <summary>
        /// Gets the provider's reference, or null when the provider did not return one.
        /// </summary>
        public string? ExternalReference { get; } = externalReference;

        /// <summary>
        /// Gets the provider failure code, or null when the attempt did not fail.
        /// </summary>
        public string? FailureCode { get; } = failureCode;

        /// <summary>
        /// Gets the provider-neutral state.
        /// </summary>
        public ProviderPaymentState State { get; } = state;
    }
}
