// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// Resolves the active credential set for an exact provider, owner and mode and opens its secrets.
    /// Resolution is exact; there is no fallback to another mode, owner or row.
    /// </summary>
    public sealed class ProviderCredentialResolver
    {
        private readonly ProviderCredentialSealer sealer;
        private readonly IProviderCredentialStore store;

        /// <summary>
        /// Creates a resolver.
        /// </summary>
        /// <param name="store">The credential store.</param>
        /// <param name="sealer">The sealer used to open stored secrets.</param>
        /// <exception cref="ArgumentNullException"><paramref name="store"/> or <paramref name="sealer"/> is null.</exception>
        public ProviderCredentialResolver(IProviderCredentialStore store, ProviderCredentialSealer sealer)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(sealer);
            this.store = store;
            this.sealer = sealer;
        }

        /// <summary>
        /// Resolves the active credential set for the exact provider, owner and mode.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="ownerId">The owner (merchant or tenant) identifier.</param>
        /// <param name="mode">The mode (test or live).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The resolved credential set and its opened secrets.</returns>
        /// <exception cref="ProviderCredentialsMissingException">No active credential set exists for the exact requested combination.</exception>
        public async Task<ResolvedProviderCredentials> ResolveAsync(PaymentProvider provider, string ownerId, PaymentMode mode, CancellationToken cancellationToken)
        {
            ProviderCredentialSet? set = await store.FindActiveAsync(provider, ownerId, mode, cancellationToken).ConfigureAwait(false);
            if (ownerId == null)
            {
                throw new ArgumentNullException(nameof(ownerId));
            }

            if (set == null || !set.Active)
            {
                LogMessage.Warning("Provider credentials missing. provider=" + provider.ToString() + " ownerId=" + ownerId + " mode=" + mode.ToString() + ".");
                throw new ProviderCredentialsMissingException(provider, ownerId, mode);
            }

            ProviderSecrets secrets = sealer.Open(set);
            return new ResolvedProviderCredentials(set, secrets);
        }
    }
}
