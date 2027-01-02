// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>
    /// In-memory credential provider that holds secrets in ephemeral memory only.
    /// Secrets are keyed by the explicit credential key from the opaque reference, validated on
    /// entry, and cleared when the provider is disposed. No secret is ever written to disk.
    /// </summary>
    public sealed class InMemoryCredentialProvider : ICredentialProvider, IDisposable
    {
        private const string CredentialPrefix = "The credential '";
        private readonly System.Threading.Lock _lock = new System.Threading.Lock();
        private readonly HashSet<string> _revoked = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _secrets = new Dictionary<string, string>(StringComparer.Ordinal);
        private bool _disposed;

        /// <summary>Creates an in-memory provider with an explicit provider id.</summary>
        /// <param name="providerId">The provider id that credential references must name.</param>
        /// <exception cref="ArgumentException">Thrown when the provider id is empty.</exception>
        public InMemoryCredentialProvider(string providerId = "in-memory")
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                throw new ArgumentException("The provider id must not be empty.", nameof(providerId));
            }

            ProviderId = providerId;
        }

        /// <inheritdoc />
        public string ProviderId { get; }

        /// <summary>Stores a secret under an explicit key. The value is never returned from this method.</summary>
        /// <param name="key">The credential key; must not be empty.</param>
        /// <param name="value">The secret value; must not be empty.</param>
        /// <exception cref="ArgumentException">Thrown when the key or value is empty.</exception>
        /// <exception cref="ObjectDisposedException">Thrown when the provider is disposed.</exception>
        public void AddSecret(string key, string value)
        {
            ValidateKey(key);
            ValidateValue(value);
            lock (_lock)
            {
                EnsureNotDisposed();
                _secrets[key] = value;
                _revoked.Remove(key);
            }
        }

        /// <summary>Clears all stored secrets.</summary>
        public void ClearSecrets()
        {
            lock (_lock)
            {
                EnsureNotDisposed();
                _secrets.Clear();
            }
        }

        /// <summary>Deletes a stored secret and clears its revoked mark.</summary>
        /// <param name="key">The credential key; must not be empty.</param>
        /// <exception cref="ArgumentException">Thrown when the key is empty.</exception>
        /// <exception cref="ObjectDisposedException">Thrown when the provider is disposed.</exception>
        public void DeleteSecret(string key)
        {
            ValidateKey(key);
            lock (_lock)
            {
                EnsureNotDisposed();
                _secrets.Remove(key);
                _revoked.Remove(key);
            }
        }

        /// <summary>Clears all secrets from memory.</summary>
        public void Dispose()
        {
            lock (_lock)
            {
                _secrets.Clear();
                _revoked.Clear();
                _disposed = true;
            }
        }

        /// <inheritdoc />
        public Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CredentialRefValidation.EnsureProvider(credentialRef, ProviderId);
            lock (_lock)
            {
                if (_disposed)
                {
                    return Task.FromException<string>(new ObjectDisposedException(nameof(InMemoryCredentialProvider)));
                }

                if (_revoked.Contains(credentialRef.Key))
                {
                    return Task.FromException<string>(new InvalidOperationException(CredentialPrefix + credentialRef.Key + "' was revoked."));
                }

                if (_secrets.TryGetValue(credentialRef.Key, out string? value) && value != null)
                {
                    return Task.FromResult(value);
                }
            }

            return Task.FromException<string>(new InvalidOperationException(CredentialPrefix + credentialRef.Key + "' could not be resolved from provider '" + ProviderId + "'."));
        }

        /// <summary>Marks a credential key as revoked so it can no longer be resolved.</summary>
        /// <param name="key">The credential key; must not be empty.</param>
        /// <exception cref="ArgumentException">Thrown when the key is empty.</exception>
        /// <exception cref="ObjectDisposedException">Thrown when the provider is disposed.</exception>
        public void RevokeSecret(string key)
        {
            ValidateKey(key);
            lock (_lock)
            {
                EnsureNotDisposed();
                _secrets.Remove(key);
                _revoked.Add(key);
            }
        }

        /// <summary>Replaces the value of an existing secret, invalidating any previous value.</summary>
        /// <param name="key">The credential key; must exist and not be revoked.</param>
        /// <param name="value">The new secret value; must not be empty.</param>
        /// <exception cref="ArgumentException">Thrown when the key or value is empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the key does not exist or is revoked.</exception>
        /// <exception cref="ObjectDisposedException">Thrown when the provider is disposed.</exception>
        public void RotateSecret(string key, string value)
        {
            ValidateKey(key);
            ValidateValue(value);
            lock (_lock)
            {
                EnsureNotDisposed();
                if (_revoked.Contains(key))
                {
                    throw new InvalidOperationException(CredentialPrefix + key + "' is revoked and cannot be rotated.");
                }

                if (!_secrets.ContainsKey(key))
                {
                    throw new InvalidOperationException(CredentialPrefix + key + "' does not exist and cannot be rotated.");
                }

                _secrets[key] = value;
            }
        }

        /// <inheritdoc />
        public ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CredentialRefValidation.EnsureProvider(credentialRef, ProviderId);
            lock (_lock)
            {
                if (_disposed || _revoked.Contains(credentialRef.Key))
                {
                    return new ValueTask<(bool success, string? secret)>((false, null));
                }

                if (_secrets.TryGetValue(credentialRef.Key, out string? value) && value != null)
                {
                    return new ValueTask<(bool success, string? secret)>((true, value));
                }
            }

            return new ValueTask<(bool success, string? secret)>((false, null));
        }

        private void EnsureNotDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(InMemoryCredentialProvider));
            }
        }

        private static void ValidateKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("The credential key must not be empty.", nameof(key));
            }
        }

        private static void ValidateValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("The secret value must not be empty.", nameof(value));
            }
        }
    }
}
