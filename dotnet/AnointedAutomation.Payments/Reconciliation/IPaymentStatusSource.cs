// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Reconciliation
{
    /// <summary>
    /// A small contract for asking one provider for the current status of a payment attempt. Providers that only
    /// poll implement this one call without implementing every provider contract.
    /// </summary>
    public interface IPaymentStatusSource
    {
        /// <summary>
        /// Gets the provider this source answers for.
        /// </summary>
        PaymentProvider Provider { get; }

        /// <summary>
        /// Asks the provider for the current status of one attempt.
        /// </summary>
        /// <param name="internalReference">Our reference for the attempt.</param>
        /// <param name="externalReference">The provider's reference, or null when the record has none yet.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The provider's status snapshot.</returns>
        Task<ProviderStatusSnapshot> QueryStatusAsync(string internalReference, string? externalReference, CancellationToken cancellationToken);
    }
}
