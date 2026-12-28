// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for credential providers: isolation, rotation, revocation, expiry, keychain fail secure and cancellation.</summary>
    public sealed class CredentialProviderTests
    {
        /// <summary>Proves a cached secret expires after its duration, so a paused caller sees a rotation, and Invalidate forces a fresh read.</summary>
        [Fact]
        public async Task CachingProvider_ExpiresCacheAndPicksUpRotation_WhilePaused()
        {
            InMemoryCredentialProvider inner = new InMemoryCredentialProvider("source-keychain");
            inner.AddSecret("read", "first-secret");
            ManualTimeProvider clock = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
            using (CachingCredentialProvider caching = new CachingCredentialProvider(inner, TimeSpan.FromMinutes(5), clock))
            {
                CredentialRef read = new CredentialRef("source-keychain", "read");
                Assert.Equal("first-secret", await caching.ResolveAsync(read, CancellationToken.None));

                inner.RotateSecret("read", "second-secret");
                Assert.Equal("first-secret", await caching.ResolveAsync(read, CancellationToken.None));

                clock.Advance(TimeSpan.FromMinutes(6));
                Assert.Equal("second-secret", await caching.ResolveAsync(read, CancellationToken.None));

                inner.RotateSecret("read", "third-secret");
                caching.Invalidate(read);
                Assert.Equal("third-secret", await caching.ResolveAsync(read, CancellationToken.None));

                (bool success, string? secret) result = await caching.TryResolveAsync(read, CancellationToken.None);
                Assert.True(result.success);
                Assert.Equal("third-secret", result.secret);
            }
        }

        /// <summary>Proves a revoked inner secret stops resolving once the cache entry is invalidated.</summary>
        [Fact]
        public async Task CachingProvider_RevokeInner_AndInvalidate_StopsServingCachedSecret()
        {
            using (InMemoryCredentialProvider inner = new InMemoryCredentialProvider("source-keychain"))
            using (CachingCredentialProvider caching = new CachingCredentialProvider(inner, TimeSpan.FromMinutes(5)))
            {
                CredentialRef read = new CredentialRef("source-keychain", "read");
                inner.AddSecret("read", "first-secret");
                Assert.Equal("first-secret", await caching.ResolveAsync(read, CancellationToken.None));

                inner.RevokeSecret("read");
                caching.Invalidate(read);
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await caching.ResolveAsync(read, CancellationToken.None));
                (bool success, string? secret) result = await caching.TryResolveAsync(read, CancellationToken.None);
                Assert.False(result.success);
                Assert.Null(result.secret);
            }
        }

        /// <summary>Proves the caching provider validates arguments and cancels both resolve paths.</summary>
        [Fact]
        public async Task CachingProvider_RejectsBadArgumentsAndHonorsCancellation()
        {
            InMemoryCredentialProvider inner = new InMemoryCredentialProvider("source-keychain");
            inner.AddSecret("read", "first-secret");
            ManualTimeProvider clock = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

            Assert.Throws<ArgumentNullException>("inner", () => new CachingCredentialProvider(null!, TimeSpan.FromMinutes(1), clock));
            Assert.Throws<ArgumentOutOfRangeException>("cacheDuration", () => new CachingCredentialProvider(inner, TimeSpan.Zero, clock));
            Assert.Throws<ArgumentNullException>("timeProvider", () => new CachingCredentialProvider(inner, TimeSpan.FromMinutes(1), null!));

            using (CachingCredentialProvider caching = new CachingCredentialProvider(inner, TimeSpan.FromMinutes(1), clock))
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                await source.CancelAsync();
                CredentialRef read = new CredentialRef("source-keychain", "read");
                await Assert.ThrowsAsync<OperationCanceledException>(async () => await caching.ResolveAsync(read, source.Token));
                await Assert.ThrowsAsync<OperationCanceledException>(async () => await caching.TryResolveAsync(read, source.Token));
            }
        }

        /// <summary>Proves disposing the in-memory provider clears secrets and blocks further use.</summary>
        [Fact]
        public async Task InMemoryProvider_Dispose_ClearsSecrets()
        {
            InMemoryCredentialProvider provider = new InMemoryCredentialProvider("source-keychain");
            provider.AddSecret("read", "first-secret");
            CredentialRef read = new CredentialRef("source-keychain", "read");
            Assert.Equal("first-secret", await provider.ResolveAsync(read, CancellationToken.None));

            provider.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(async () => await provider.ResolveAsync(read, CancellationToken.None));
            (bool success, string? secret) result = await provider.TryResolveAsync(read, CancellationToken.None);
            Assert.False(result.success);
            Assert.Null(result.secret);
            Assert.Throws<ObjectDisposedException>(() => provider.AddSecret("read", "second-secret"));
        }

        /// <summary>Proves secrets are keyed by explicit credential id, not a hash, and source and destination providers are isolated.</summary>
        [Fact]
        public async Task InMemoryProvider_KeysByCredentialId_AndIsolatesProviders()
        {
            using (InMemoryCredentialProvider source = new InMemoryCredentialProvider("source-keychain"))
            using (InMemoryCredentialProvider destination = new InMemoryCredentialProvider("destination-keychain"))
            {
                source.AddSecret("read", "source-secret");
                source.AddSecret("write", "source-write-secret");
                destination.AddSecret("read", "destination-secret");

                CredentialRef sourceRead = new CredentialRef("source-keychain", "read");
                CredentialRef sourceWrite = new CredentialRef("source-keychain", "write");
                CredentialRef destinationRead = new CredentialRef("destination-keychain", "read");

                Assert.Equal("source-secret", await source.ResolveAsync(sourceRead, CancellationToken.None));
                Assert.Equal("source-write-secret", await source.ResolveAsync(sourceWrite, CancellationToken.None));
                Assert.Equal("destination-secret", await destination.ResolveAsync(destinationRead, CancellationToken.None));
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await source.ResolveAsync(destinationRead, CancellationToken.None));
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await destination.ResolveAsync(sourceRead, CancellationToken.None));

                (bool success, string? secret) result = await source.TryResolveAsync(new CredentialRef("source-keychain", "missing"), CancellationToken.None);
                Assert.False(result.success);
                Assert.Null(result.secret);
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await source.ResolveAsync(new CredentialRef("source-keychain", "missing"), CancellationToken.None));
            }
        }

        /// <summary>Proves rotate replaces the secret, revoke stops resolution, delete removes the entry and clear empties the store.</summary>
        [Fact]
        public async Task InMemoryProvider_RotateRevokeDelete()
        {
            using (InMemoryCredentialProvider provider = new InMemoryCredentialProvider("source-keychain"))
            {
                CredentialRef read = new CredentialRef("source-keychain", "read");
                provider.AddSecret("read", "first-secret");
                provider.RotateSecret("read", "second-secret");
                Assert.Equal("second-secret", await provider.ResolveAsync(read, CancellationToken.None));
                Assert.Throws<InvalidOperationException>(() => provider.RotateSecret("missing", "value"));

                provider.RevokeSecret("read");
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.ResolveAsync(read, CancellationToken.None));
                (bool success, string? secret) revoked = await provider.TryResolveAsync(read, CancellationToken.None);
                Assert.False(revoked.success);
                Assert.Throws<InvalidOperationException>(() => provider.RotateSecret("read", "third-secret"));

                provider.DeleteSecret("read");
                Assert.Throws<InvalidOperationException>(() => provider.RotateSecret("read", "third-secret"));
                provider.AddSecret("read", "fourth-secret");
                Assert.Equal("fourth-secret", await provider.ResolveAsync(read, CancellationToken.None));

                provider.ClearSecrets();
                (bool success, string? secret) cleared = await provider.TryResolveAsync(read, CancellationToken.None);
                Assert.False(cleared.success);
                Assert.Null(cleared.secret);
            }
        }

        /// <summary>Proves null or empty keys, secrets and provider ids fail fast with the parameter named.</summary>
        [Fact]
        public async Task InMemoryProvider_ValidatesKeysAndSecrets()
        {
            Assert.Throws<ArgumentException>("providerId", () => new InMemoryCredentialProvider(" "));
            using (InMemoryCredentialProvider provider = new InMemoryCredentialProvider("source-keychain"))
            {
                Assert.Throws<ArgumentException>("key", () => provider.AddSecret(" ", "value"));
                Assert.Throws<ArgumentException>("value", () => provider.AddSecret("read", " "));
                Assert.Throws<ArgumentException>("value", () => provider.AddSecret("read", string.Empty));
                await Assert.ThrowsAsync<ArgumentNullException>("credentialRef", async () => await provider.ResolveAsync(null!, CancellationToken.None));
                await Assert.ThrowsAsync<ArgumentNullException>("credentialRef", async () => await provider.TryResolveAsync(null!, CancellationToken.None));
            }
        }

        /// <summary>Proves an available OS keychain provider resolves its secret and reports the read attempt.</summary>
        [Fact]
        public async Task KeychainProvider_Available_ResolvesSecret()
        {
            MockKeychainProvider provider = new MockKeychainProvider("macos-keychain", "macos", true, "keychain-secret");
            Assert.True(await provider.IsAvailableAsync(CancellationToken.None));
            CredentialRef read = new CredentialRef("macos-keychain", "read");
            Assert.Equal("keychain-secret", await provider.ResolveAsync(read, CancellationToken.None));
            Assert.True(provider.ReadAttempted);
            (bool success, string? secret) result = await provider.TryResolveAsync(read, CancellationToken.None);
            Assert.True(result.success);
            Assert.Equal("keychain-secret", result.secret);
        }

        /// <summary>Proves an unavailable OS keychain provider fails secure without reading any secret or falling back to plaintext.</summary>
        [Fact]
        public async Task KeychainProvider_Unavailable_FailsSecure()
        {
            MockKeychainProvider provider = new MockKeychainProvider("linux-keychain", "linux", false, "should-not-be-read");
            Assert.False(await provider.IsAvailableAsync(CancellationToken.None));
            CredentialRef read = new CredentialRef("linux-keychain", "read");
            await Assert.ThrowsAsync<KeychainUnavailableException>(async () => await provider.ResolveAsync(read, CancellationToken.None));
            (bool success, string? secret) result = await provider.TryResolveAsync(read, CancellationToken.None);
            Assert.False(result.success);
            Assert.Null(result.secret);
            Assert.False(provider.ReadAttempted);
        }

        /// <summary>Proves the no-credential provider fails secure and honors cancellation.</summary>
        [Fact]
        public async Task NoCredentialProvider_FailsSecure()
        {
            NoCredentialProvider provider = new NoCredentialProvider();
            CredentialRef read = new CredentialRef("source-keychain", "read");
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.ResolveAsync(read, CancellationToken.None));
            (bool success, string? secret) result = await provider.TryResolveAsync(read, CancellationToken.None);
            Assert.False(result.success);
            Assert.Null(result.secret);
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                await source.CancelAsync();
                await Assert.ThrowsAsync<OperationCanceledException>(async () => await provider.ResolveAsync(read, source.Token));
                await Assert.ThrowsAsync<OperationCanceledException>(async () => await provider.TryResolveAsync(read, source.Token));
            }
        }

        private sealed class ManualTimeProvider : TimeProvider
        {
            private DateTimeOffset _utcNow;

            public ManualTimeProvider(DateTimeOffset utcNow)
            {
                _utcNow = utcNow;
            }

            public void Advance(TimeSpan delta)
            {
                _utcNow = _utcNow.Add(delta);
            }

            public override DateTimeOffset GetUtcNow()
            {
                return _utcNow;
            }
        }

        private sealed class MockKeychainProvider : KeychainCredentialProvider
        {
            private readonly bool _available;
            private readonly string _platform;
            private readonly string _providerId;
            private readonly string? _secret;

            public MockKeychainProvider(string providerId, string platform, bool available, string? secret)
            {
                _providerId = providerId;
                _platform = platform;
                _available = available;
                _secret = secret;
            }

            public override string Platform
            {
                get { return _platform; }
            }

            public override string ProviderId
            {
                get { return _providerId; }
            }

            public bool ReadAttempted { get; private set; }

            public override Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult(_available);
            }

            protected override Task<string?> ReadSecretAsync(CredentialRef credentialRef, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ReadAttempted = true;
                return Task.FromResult(_secret);
            }
        }
    }
}
