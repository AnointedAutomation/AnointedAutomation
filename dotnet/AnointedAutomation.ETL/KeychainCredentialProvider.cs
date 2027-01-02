// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>
    /// Base class for OS keychain and vault providers. It checks availability before every read
    /// and fails secure when the keychain is unavailable. Implementations supply the platform
    /// specific secret read in <see cref="ReadSecretAsync"/>.
    /// </summary>
    public abstract class KeychainCredentialProvider : IKeychainCredentialProvider
    {
        /// <summary>Gets the platform name (for example "windows", "macos" or "linux").</summary>
        public abstract string Platform { get; }

        /// <summary>Gets the provider id that credential references must name.</summary>
        public abstract string ProviderId { get; }

        /// <summary>Checks whether the OS keychain or vault is available for reads.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True when the keychain is available.</returns>
        public abstract Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

        /// <summary>Resolves the secret value, failing secure when the keychain is unavailable.</summary>
        /// <param name="credentialRef">The opaque credential reference to resolve.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The secret value.</returns>
        /// <exception cref="KeychainUnavailableException">Thrown when the keychain is unavailable.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the secret is not found.</exception>
        public async Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CredentialRefValidation.EnsureProvider(credentialRef, ProviderId);
            bool available = await IsAvailableAsync(cancellationToken).ConfigureAwait(false);
            if (!available)
            {
                throw new KeychainUnavailableException("The keychain provider '" + ProviderId + "' on " + Platform + " is not available.");
            }

            string? secret = await ReadSecretAsync(credentialRef, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException("The credential '" + credentialRef.Key + "' was not found in keychain provider '" + ProviderId + "'.");
            }

            return secret;
        }

        /// <summary>Attempts to resolve a secret; an unavailable keychain returns false without reading.</summary>
        /// <param name="credentialRef">The opaque credential reference to resolve.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A tuple of success and the secret value when successful.</returns>
        public async ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CredentialRefValidation.EnsureProvider(credentialRef, ProviderId);
            bool available = await IsAvailableAsync(cancellationToken).ConfigureAwait(false);
            if (!available)
            {
                return (false, null);
            }

            string? secret = await ReadSecretAsync(credentialRef, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(secret))
            {
                return (false, null);
            }

            return (true, secret);
        }

        /// <summary>Reads a secret from the platform keychain. Return null when the entry does not exist.</summary>
        /// <param name="credentialRef">The opaque credential reference to read.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The secret, or null when the entry does not exist.</returns>
        protected abstract Task<string?> ReadSecretAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default);

    }
}
