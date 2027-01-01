// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// The persistence contract for <see cref="ProviderCredentialSet"/> records. The caller implements it over its
    /// database. Implementations must enforce a unique partial index on (<c>Provider</c>, <c>OwnerId</c>, <c>Mode</c>)
    /// where <c>Active</c> is true so at most one active credential set exists for an exact provider, owner and mode.
    /// </summary>
    public interface IProviderCredentialStore
    {
        /// <summary>
        /// Finds the active credential set for the exact provider, owner and mode.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="ownerId">The owner (merchant or tenant) identifier.</param>
        /// <param name="mode">The mode (test or live).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The active credential set, or null when none exists for that exact combination.</returns>
        Task<ProviderCredentialSet?> FindActiveAsync(PaymentProvider provider, string ownerId, PaymentMode mode, CancellationToken cancellationToken);
    }
}
