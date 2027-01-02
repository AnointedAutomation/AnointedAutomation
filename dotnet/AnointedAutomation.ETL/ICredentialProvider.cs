// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>
    /// Provides secret values for <see cref="CredentialRef"/> resolution at execution time.
    /// Secret material stays inside the provider and is never stored in a migration plan.
    /// </summary>
    public interface ICredentialProvider
    {
        /// <summary>Gets the provider id that credential references must name.</summary>
        string ProviderId { get; }

        /// <summary>Resolves the secret value for the given credential reference.</summary>
        /// <param name="credentialRef">The opaque credential reference to resolve.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The secret value.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the secret cannot be resolved.</exception>
        Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default);

        /// <summary>Attempts to resolve the secret, returning success false when it is not available.</summary>
        /// <param name="credentialRef">The opaque credential reference to resolve.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A tuple of success and the secret value when successful.</returns>
        ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default);
    }
}
