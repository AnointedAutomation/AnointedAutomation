// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;
using AnointedAutomation.Payments.Credentials;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Credentials
{
    /// <summary>
    /// Proves the resolver returns secrets only for an exact active provider-owner-mode match and fails fast otherwise.
    /// </summary>
    public class ProviderCredentialResolverTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Proves an exact active match resolves and returns opened secrets.
        /// </summary>
        [Fact]
        public async Task Resolve_ExactMatch_ReturnsSecrets()
        {
            ProviderCredentialSealer sealer = NewSealer();
            ProviderCredentialSet set = sealer.Seal(
                "cred-1",
                PaymentProvider.Stripe,
                "owner-a",
                PaymentMode.Live,
                new Dictionary<string, string>(StringComparer.Ordinal) { { "apiKey", "sk_live_abc123" } },
                new Dictionary<string, string>(StringComparer.Ordinal),
                Now);
            FakeProviderCredentialStore store = new FakeProviderCredentialStore();
            store.Add(set);
            ProviderCredentialResolver resolver = new ProviderCredentialResolver(store, sealer);

            ResolvedProviderCredentials resolved = await resolver.ResolveAsync(PaymentProvider.Stripe, "owner-a", PaymentMode.Live, CancellationToken.None);

            Assert.Same(set, resolved.Set);
            Assert.Equal("sk_live_abc123", resolved.Secrets.Get("apiKey"));
        }

        /// <summary>
        /// Proves an inactive stored set is rejected even when the provider, owner and mode match.
        /// </summary>
        [Fact]
        public async Task Resolve_InactiveSet_Throws()
        {
            ProviderCredentialSealer sealer = NewSealer();
            ProviderCredentialSet active = sealer.Seal(
                "cred-1",
                PaymentProvider.Stripe,
                "owner-a",
                PaymentMode.Live,
                new Dictionary<string, string>(StringComparer.Ordinal) { { "apiKey", "sk_live_abc123" } },
                new Dictionary<string, string>(StringComparer.Ordinal),
                Now);
            ProviderCredentialSet inactive = new ProviderCredentialSet(
                active.Id,
                active.Provider,
                active.OwnerId,
                active.Mode,
                false,
                active.KeyVersion,
                active.Nonce,
                active.SealedSecrets,
                active.PublicSettings,
                active.CreatedAtUtc,
                active.RotatedAtUtc);
            FakeProviderCredentialStore store = new FakeProviderCredentialStore();
            store.Add(inactive);
            ProviderCredentialResolver resolver = new ProviderCredentialResolver(store, sealer);

            await Assert.ThrowsAsync<ProviderCredentialsMissingException>(() => resolver.ResolveAsync(PaymentProvider.Stripe, "owner-a", PaymentMode.Live, CancellationToken.None));
        }
        /// <summary>
        /// Proves a test-mode record is not used when live mode is requested.
        /// </summary>
        [Fact]
        public async Task Resolve_OnlyTestModeStored_LiveRequested_Throws()
        {
            ProviderCredentialSealer sealer = NewSealer();
            ProviderCredentialSet testSet = sealer.Seal(
                "cred-test",
                PaymentProvider.Stripe,
                "owner-a",
                PaymentMode.Test,
                new Dictionary<string, string>(StringComparer.Ordinal) { { "apiKey", "sk_test_abc123" } },
                new Dictionary<string, string>(StringComparer.Ordinal),
                Now);
            FakeProviderCredentialStore store = new FakeProviderCredentialStore();
            store.Add(testSet);
            ProviderCredentialResolver resolver = new ProviderCredentialResolver(store, sealer);

            ProviderCredentialsMissingException ex = await Assert.ThrowsAsync<ProviderCredentialsMissingException>(() => resolver.ResolveAsync(PaymentProvider.Stripe, "owner-a", PaymentMode.Live, CancellationToken.None));

            Assert.Equal(PaymentMode.Live, ex.Mode);
            Assert.Equal("owner-a", ex.OwnerId);
        }

        private static ProviderCredentialSealer NewSealer()
        {
            byte[] key = new byte[32];
            for (int i = 0; i < key.Length; i++)
            {
                key[i] = (byte)(10 + i);
            }

            return new ProviderCredentialSealer(new Dictionary<int, byte[]> { { 1, key } }, 1);
        }

        private sealed class FakeProviderCredentialStore : IProviderCredentialStore
        {
            private readonly List<ProviderCredentialSet> sets = new List<ProviderCredentialSet>();

            public void Add(ProviderCredentialSet set)
            {
                sets.Add(set);
            }

            public Task<ProviderCredentialSet?> FindActiveAsync(PaymentProvider provider, string ownerId, PaymentMode mode, CancellationToken cancellationToken)
            {
                for (int i = 0; i < sets.Count; i++)
                {
                    ProviderCredentialSet candidate = sets[i];
                    if (candidate.Provider == provider && string.Equals(candidate.OwnerId, ownerId, StringComparison.Ordinal) && candidate.Mode == mode && candidate.Active)
                    {
                        return Task.FromResult<ProviderCredentialSet?>(candidate);
                    }
                }

                return Task.FromResult<ProviderCredentialSet?>(null);
            }
        }
    }
}



