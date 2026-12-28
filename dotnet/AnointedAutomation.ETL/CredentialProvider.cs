// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Provides secret values for <see cref="CredentialRef"/> resolution at execution time.
    /// Implementations may use OS keychains, customer vault integrations, or environment
    /// providers. The secret is never stored persistently in a migration plan.
    /// </summary>
    public interface ICredentialProvider
    {
        /// <summary>Resolves the secret value for the given credential reference.</summary>
        /// <param name="credentialRef">The credential reference to resolve.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The secret value.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the secret cannot be resolved.</exception>
        Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default);

        /// <summary>Attempts to resolve the secret, returning true when successful.</summary>
        /// <param name="credentialRef">The credential reference to resolve.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A tuple of (success, secret).</returns>
        ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// In-memory credential provider that holds secrets in ephemeral memory only.
    /// Connections that are not saved persist only in memory and are cleared when the
    /// provider is disposed. This prevents plaintext secrets from being written to disk
    /// or persisted in migration plans.
    /// </summary>
    public sealed class InMemoryCredentialProvider : ICredentialProvider
    {
        private readonly object _lock = new object();
        private readonly Dictionary<string, string> _secrets = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Adds a secret to the in-memory provider.</summary>
        /// <param name="key">The key under which to store the secret.</param>
        /// <param name="value">The secret value.</param>
        public void AddSecret(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("The key must not be empty.", nameof(key));
            }

            lock (_lock)
            {
                _secrets[key] = value;
            }
        }

        /// <summary>Clears all stored secrets.</summary>
        public void ClearSecrets()
        {
            lock (_lock)
            {
                _secrets.Clear();
            }
        }

        /// <inheritdoc />
        public async Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            if (!credentialRef.HasValue)
            {
                throw new InvalidOperationException("The credential reference has no secret material.");
            }

            string key = CredentialRefKey(credentialRef);

            lock (_lock)
            {
                if (_secrets.TryGetValue(key, out string? value))
                {
                    return value;
                }
            }

            throw new InvalidOperationException("The secret could not be resolved from the in-memory provider.");
        }

        /// <inheritdoc />
        public ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            if (!credentialRef.HasValue)
            {
                return new ValueTask<(bool success, string? secret)>((false, null));
            }

            string key = CredentialRefKey(credentialRef);

            lock (_lock)
            {
                if (_secrets.TryGetValue(key, out string? value))
                {
                    return new ValueTask<(bool success, string? secret)>((true, value));
                }
            }

            return new ValueTask<(bool success, string? secret)>((false, null));
        }

        private static string CredentialRefKey(CredentialRef credentialRef)
        {
            // Use the hash of the secret value as the key so the same secret
            // stored under different CredentialRef instances can be resolved.
            return credentialRef.GetValue().GetHashCode().ToString("x", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// No-op credential provider that always fails to resolve. Used when no
    /// secret management is configured; causes failures to fail secure.
    /// </summary>
    public sealed class NoCredentialProvider : ICredentialProvider
    {
        /// <inheritdoc />
        public Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("No credential provider configured; cannot resolve secret.");
        }

        /// <inheritdoc />
        public ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            return new ValueTask<(bool success, string? secret)>((false, null));
        }
    }
}