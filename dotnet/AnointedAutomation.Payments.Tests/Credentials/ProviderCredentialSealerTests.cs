// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using AnointedAutomation.Enums;
using AnointedAutomation.Payments.Credentials;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Credentials
{
    /// <summary>
    /// Proves the provider credential sealer seals and opens secret settings, binds ciphertext to row identity,
    /// rejects tampering and unknown keys, and reseals across key versions without leaking secrets.
    /// </summary>
    public class ProviderCredentialSealerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Proves construction fails when the declared current key version is missing from the key set.
        /// </summary>
        [Fact]
        public void Ctor_CurrentVersionMissing_Throws()
        {
            byte[] key = NewKey(1);

            Assert.Throws<ArgumentException>(() => new ProviderCredentialSealer(new Dictionary<int, byte[]> { { 1, key } }, 2));
        }

        /// <summary>
        /// Proves a 31-byte master key is rejected at construction.
        /// </summary>
        [Fact]
        public void Ctor_Key31Bytes_Throws()
        {
            byte[] shortKey = new byte[31];

            Assert.Throws<ArgumentException>(() => new ProviderCredentialSealer(new Dictionary<int, byte[]> { { 1, shortKey } }, 1));
        }

        /// <summary>
        /// Proves a sealed blob moved to another row id fails to open because associated data binds id to ciphertext.
        /// </summary>
        [Fact]
        public void Open_BlobMovedToOtherRowId_ThrowsCredentialOpenException()
        {
            ProviderCredentialSealer sealer = SealerWithOneKey();
            ProviderCredentialSet original = SealDefault(sealer, "cred-1", "owner-a");
            ProviderCredentialSet moved = new ProviderCredentialSet(
                "cred-2",
                original.Provider,
                original.OwnerId,
                original.Mode,
                original.Active,
                original.KeyVersion,
                original.Nonce,
                original.SealedSecrets,
                original.PublicSettings,
                original.CreatedAtUtc,
                original.RotatedAtUtc);

            CredentialOpenException ex = Assert.Throws<CredentialOpenException>(() => sealer.Open(moved));

            Assert.Equal("cred-2", ex.CredentialId);
            Assert.DoesNotContain("sk_live_abc123", ex.Message);
        }

        /// <summary>
        /// Proves a tampered ciphertext byte is detected and rejected.
        /// </summary>
        [Fact]
        public void Open_TamperedCiphertextByte_Throws()
        {
            ProviderCredentialSealer sealer = SealerWithOneKey();
            ProviderCredentialSet original = SealDefault(sealer, "cred-1", "owner-a");
            byte[] tampered = Copy(original.SealedSecrets);
            tampered[0] = (byte)(tampered[0] ^ 0xFF);
            ProviderCredentialSet broken = new ProviderCredentialSet(
                original.Id,
                original.Provider,
                original.OwnerId,
                original.Mode,
                original.Active,
                original.KeyVersion,
                original.Nonce,
                tampered,
                original.PublicSettings,
                original.CreatedAtUtc,
                original.RotatedAtUtc);

            Assert.Throws<CredentialOpenException>(() => sealer.Open(broken));
        }

        /// <summary>
        /// Proves opening with an unknown key version fails with a clear credential-open error.
        /// </summary>
        [Fact]
        public void Open_UnknownKeyVersion_Throws()
        {
            ProviderCredentialSealer sealer = SealerWithOneKey();
            ProviderCredentialSet original = SealDefault(sealer, "cred-1", "owner-a");
            ProviderCredentialSet wrongVersion = new ProviderCredentialSet(
                original.Id,
                original.Provider,
                original.OwnerId,
                original.Mode,
                original.Active,
                original.KeyVersion + 1,
                original.Nonce,
                original.SealedSecrets,
                original.PublicSettings,
                original.CreatedAtUtc,
                original.RotatedAtUtc);

            CredentialOpenException ex = Assert.Throws<CredentialOpenException>(() => sealer.Open(wrongVersion));

            Assert.Equal(original.KeyVersion + 1, ex.KeyVersion);
        }

        /// <summary>
        /// Proves resealing a record already at the current key version returns the same instance unchanged.
        /// </summary>
        [Fact]
        public void Reseal_AlreadyCurrent_ReturnsSameInstance()
        {
            ProviderCredentialSealer sealer = SealerWithOneKey();
            ProviderCredentialSet original = SealDefault(sealer, "cred-1", "owner-a");

            ProviderCredentialSet resealed = sealer.Reseal(original, Now.AddDays(1));

            Assert.Same(original, resealed);
        }

        /// <summary>
        /// Proves resealing an old-version record opens with the old key and reseals with the current key and sets RotatedAtUtc.
        /// </summary>
        [Fact]
        public void Reseal_OldVersion_OpensWithNewVersionAndSetsRotatedAt()
        {
            byte[] keyV1 = NewKey(1);
            byte[] keyV2 = NewKey(2);
            ProviderCredentialSealer sealerV1 = new ProviderCredentialSealer(new Dictionary<int, byte[]> { { 1, keyV1 } }, 1);
            ProviderCredentialSet original = SealDefault(sealerV1, "cred-1", "owner-a");
            ProviderCredentialSealer sealerV2 = new ProviderCredentialSealer(
                new Dictionary<int, byte[]> { { 1, keyV1 }, { 2, keyV2 } },
                2);

            DateTime rotatedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
            ProviderCredentialSet resealed = sealerV2.Reseal(original, rotatedAt);

            Assert.Equal(2, resealed.KeyVersion);
            Assert.Equal(rotatedAt, resealed.RotatedAtUtc);
            Assert.NotSame(original, resealed);
            ProviderSecrets opened = sealerV2.Open(resealed);
            Assert.Equal("sk_live_abc123", opened.Get("apiKey"));
        }

        /// <summary>
        /// Proves seal then open round-trips every secret value and preserves public settings and identity.
        /// </summary>
        [Fact]
        public void SealThenOpen_RoundTripsEverySecret()
        {
            byte[] key = NewKey(1);
            ProviderCredentialSealer sealer = new ProviderCredentialSealer(new Dictionary<int, byte[]> { { 1, key } }, 1);
            Dictionary<string, string> secrets = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "apiKey", "sk_live_abc123" },
                { "webhookSecret", "whsec_topsecret" }
            };
            Dictionary<string, string> publicSettings = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "merchantId", "acct_42" }
            };

            ProviderCredentialSet set = sealer.Seal("cred-1", PaymentProvider.Stripe, "owner-a", PaymentMode.Live, secrets, publicSettings, Now);
            ProviderSecrets opened = sealer.Open(set);

            Assert.Equal("sk_live_abc123", opened.Get("apiKey"));
            Assert.Equal("whsec_topsecret", opened.Get("webhookSecret"));
            Assert.Equal("acct_42", set.PublicSettings["merchantId"]);
            Assert.Equal(1, set.KeyVersion);
            Assert.Equal("cred-1", set.Id);
            Assert.Equal(PaymentProvider.Stripe, set.Provider);
            Assert.Equal("owner-a", set.OwnerId);
            Assert.Equal(PaymentMode.Live, set.Mode);
        }

        /// <summary>
        /// Proves sealing with an empty secrets dictionary is rejected.
        /// </summary>
        [Fact]
        public void Seal_EmptySecrets_Throws()
        {
            ProviderCredentialSealer sealer = SealerWithOneKey();

            Assert.Throws<ArgumentException>(() => sealer.Seal(
                "cred-1",
                PaymentProvider.Stripe,
                "owner-a",
                PaymentMode.Test,
                new Dictionary<string, string>(),
                new Dictionary<string, string>(),
                Now));
        }
        private static byte[] Copy(byte[] value)
        {
            byte[] copy = new byte[value.Length];
            Buffer.BlockCopy(value, 0, copy, 0, value.Length);
            return copy;
        }

        private static byte[] NewKey(byte seed)
        {
            byte[] key = new byte[32];
            for (int i = 0; i < key.Length; i++)
            {
                key[i] = (byte)(seed + i);
            }

            return key;
        }

        private static ProviderCredentialSet SealDefault(ProviderCredentialSealer sealer, string id, string ownerId)
        {
            return sealer.Seal(
                id,
                PaymentProvider.Stripe,
                ownerId,
                PaymentMode.Live,
                new Dictionary<string, string>(StringComparer.Ordinal) { { "apiKey", "sk_live_abc123" } },
                new Dictionary<string, string>(StringComparer.Ordinal) { { "merchantId", "acct_42" } },
                Now);
        }

        private static ProviderCredentialSealer SealerWithOneKey()
        {
            return new ProviderCredentialSealer(new Dictionary<int, byte[]> { { 1, NewKey(1) } }, 1);
        }
    }
}



