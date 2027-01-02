// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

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
        private readonly System.Threading.Lock _lock = new System.Threading.Lock();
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
}
