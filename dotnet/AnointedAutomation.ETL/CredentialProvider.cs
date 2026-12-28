// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Shared checks for opaque credential references.</summary>
    internal static class CredentialRefValidation
    {
        /// <summary>Checks that the reference is not null and names the expected provider.</summary>
        /// <param name="credentialRef">The reference to check.</param>
        /// <param name="providerId">The provider id the reference must name.</param>
        /// <exception cref="ArgumentNullException">Thrown when the reference is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the reference names a different provider.</exception>
        internal static void EnsureProvider(CredentialRef credentialRef, string providerId)
        {
            if (credentialRef == null)
            {
                throw new ArgumentNullException(nameof(credentialRef));
            }

            if (!string.Equals(credentialRef.ProviderId, providerId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The credential reference targets provider '" + credentialRef.ProviderId + "', not '" + providerId + "'.");
            }
        }
    }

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

    /// <summary>
    /// Operating system keychain or customer vault provider contract. Implementations must fail
    /// secure when the keychain is locked, missing or unavailable; they never fall back to plaintext.
    /// </summary>
    public interface IKeychainCredentialProvider : ICredentialProvider
    {
        /// <summary>Gets the platform name (for example "windows", "macos" or "linux").</summary>
        string Platform { get; }

        /// <summary>Checks whether the OS keychain or vault is available for reads.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True when the keychain is available.</returns>
        Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>Thrown when an OS keychain or vault provider is not available; resolution fails secure.</summary>
    public sealed class KeychainUnavailableException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A safe message that must not contain secrets.</param>
        public KeychainUnavailableException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }
    }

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

    /// <summary>
    /// In-memory credential provider that holds secrets in ephemeral memory only.
    /// Secrets are keyed by the explicit credential key from the opaque reference, validated on
    /// entry, and cleared when the provider is disposed. No secret is ever written to disk.
    /// </summary>
    public sealed class InMemoryCredentialProvider : ICredentialProvider, IDisposable
    {
        private const string CredentialPrefix = "The credential '";
        private readonly object _lock = new object();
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

    /// <summary>
    /// Caches resolved secrets for a bounded duration so a paused or long-running caller picks up
    /// a rotated secret after the cache expires. The cache does not observe a rotation or
    /// revocation in the inner provider on its own: call <see cref="Invalidate"/> or
    /// <see cref="InvalidateAll"/> right after a rotation or revocation so a revoked secret is no
    /// longer served. The cache holds secrets in memory only and is cleared on dispose.
    /// Cancellation is honored on every call.
    /// </summary>
    public sealed class CachingCredentialProvider : ICredentialProvider, IDisposable
    {
        private readonly TimeSpan _cacheDuration;
        private readonly Dictionary<string, CacheEntry> _cache = new Dictionary<string, CacheEntry>(StringComparer.Ordinal);
        private readonly ICredentialProvider _inner;
        private readonly object _lock = new object();
        private readonly TimeProvider _timeProvider;

        /// <summary>Creates a caching provider with the system clock.</summary>
        /// <param name="inner">The provider that resolves secrets.</param>
        /// <param name="cacheDuration">How long a resolved secret stays cached; must be positive.</param>
        public CachingCredentialProvider(ICredentialProvider inner, TimeSpan cacheDuration)
            : this(inner, cacheDuration, TimeProvider.System)
        {
        }

        /// <summary>Creates a caching provider with an explicit clock.</summary>
        /// <param name="inner">The provider that resolves secrets.</param>
        /// <param name="cacheDuration">How long a resolved secret stays cached; must be positive.</param>
        /// <param name="timeProvider">The clock used for cache expiry.</param>
        /// <exception cref="ArgumentNullException">Thrown when inner or the clock is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the cache duration is not positive.</exception>
        public CachingCredentialProvider(ICredentialProvider inner, TimeSpan cacheDuration, TimeProvider timeProvider)
        {
            if (inner == null)
            {
                throw new ArgumentNullException(nameof(inner));
            }

            if (cacheDuration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(cacheDuration), "The cache duration must be positive.");
            }

            if (timeProvider == null)
            {
                throw new ArgumentNullException(nameof(timeProvider));
            }

            _inner = inner;
            _cacheDuration = cacheDuration;
            _timeProvider = timeProvider;
        }

        /// <inheritdoc />
        public string ProviderId
        {
            get { return _inner.ProviderId; }
        }

        /// <summary>Clears all cached secrets.</summary>
        public void Dispose()
        {
            lock (_lock)
            {
                _cache.Clear();
            }
        }

        /// <summary>Removes one credential from the cache so the next resolution reads the current secret. Call this right after a rotation or revocation in the inner provider.</summary>
        /// <param name="credentialRef">The credential reference to invalidate.</param>
        /// <exception cref="ArgumentNullException">Thrown when the reference is null.</exception>
        public void Invalidate(CredentialRef credentialRef)
        {
            if (credentialRef == null)
            {
                throw new ArgumentNullException(nameof(credentialRef));
            }

            lock (_lock)
            {
                _cache.Remove(CacheKey(credentialRef));
            }
        }

        /// <summary>Clears all cached secrets, for example after a rotation event.</summary>
        public void InvalidateAll()
        {
            lock (_lock)
            {
                _cache.Clear();
            }
        }

        /// <inheritdoc />
        public async Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (credentialRef == null)
            {
                throw new ArgumentNullException(nameof(credentialRef));
            }

            string? cached = TryGetCached(credentialRef);
            if (cached != null)
            {
                return cached;
            }

            string secret = await _inner.ResolveAsync(credentialRef, cancellationToken).ConfigureAwait(false);
            Store(credentialRef, secret);
            return secret;
        }

        /// <inheritdoc />
        public async ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (credentialRef == null)
            {
                throw new ArgumentNullException(nameof(credentialRef));
            }

            string? cached = TryGetCached(credentialRef);
            if (cached != null)
            {
                return (true, cached);
            }

            (bool success, string? secret) result = await _inner.TryResolveAsync(credentialRef, cancellationToken).ConfigureAwait(false);
            if (result.success && result.secret != null)
            {
                Store(credentialRef, result.secret);
            }

            return result;
        }

        private static string CacheKey(CredentialRef credentialRef)
        {
            return credentialRef.ProviderId + "\n" + credentialRef.Key;
        }

        private void Store(CredentialRef credentialRef, string secret)
        {
            DateTimeOffset expiresAt = _timeProvider.GetUtcNow().Add(_cacheDuration);
            lock (_lock)
            {
                _cache[CacheKey(credentialRef)] = new CacheEntry(secret, expiresAt);
            }
        }

        private string? TryGetCached(CredentialRef credentialRef)
        {
            string key = CacheKey(credentialRef);
            lock (_lock)
            {
                CacheEntry? entry;
                if (!_cache.TryGetValue(key, out entry) || entry == null)
                {
                    return null;
                }

                if (entry.ExpiresAtUtc <= _timeProvider.GetUtcNow())
                {
                    _cache.Remove(key);
                    return null;
                }

                return entry.Value;
            }
        }

        private sealed class CacheEntry
        {
            public CacheEntry(string value, DateTimeOffset expiresAtUtc)
            {
                Value = value;
                ExpiresAtUtc = expiresAtUtc;
            }

            public DateTimeOffset ExpiresAtUtc { get; }

            public string Value { get; }
        }
    }

    /// <summary>
    /// No-op credential provider that always fails to resolve. Used when no secret management is
    /// configured; every resolution fails secure.
    /// </summary>
    public sealed class NoCredentialProvider : ICredentialProvider
    {
        /// <inheritdoc />
        public string ProviderId
        {
            get { return "none"; }
        }

        /// <inheritdoc />
        public Task<string> ResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateCredentialRef(credentialRef);
            return Task.FromException<string>(new InvalidOperationException("No credential provider configured; cannot resolve secret."));
        }

        /// <inheritdoc />
        public ValueTask<(bool success, string? secret)> TryResolveAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateCredentialRef(credentialRef);
            return new ValueTask<(bool success, string? secret)>((false, null));
        }

        private static void ValidateCredentialRef(CredentialRef credentialRef)
        {
            if (credentialRef == null)
            {
                throw new ArgumentNullException(nameof(credentialRef));
            }
        }
    }
}
