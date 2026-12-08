// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Behaviour of the primitives beyond the frozen corpus: agreement with the platform, edge lengths, tampering and
    /// argument checks that a caller depends on.
    /// </summary>
    public class PrimitiveTests
    {
        /// <summary>
        /// Proves our HMAC-SHA256 agrees with the platform HMAC on short, block sized and long keys, including keys
        /// that must be hashed before use.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(32)]
        [InlineData(64)]
        [InlineData(65)]
        [InlineData(200)]
        public void HmacSha256_AgreesWithThePlatform(int keyLength)
        {
            byte[] key = RandomNumberGenerator.GetBytes(keyLength);
            byte[] message = RandomNumberGenerator.GetBytes(333);
            byte[] expected = HMACSHA256.HashData(key, message);
            Assert.Equal(expected, HmacSha256.Compute(key, message));
            Assert.True(HmacSha256.Verify(key, message, expected));
            Assert.False(HmacSha256.Verify(key, message, expected.AsSpan(0, 31)));
        }

        /// <summary>
        /// Proves a one bit change in the HMAC input, key or tag is always detected.
        /// </summary>
        [Fact]
        public void HmacSha256_DetectsOneBitChanges()
        {
            byte[] key = Encoding.UTF8.GetBytes("anointed chat franking key");
            byte[] message = Encoding.UTF8.GetBytes("a message the relay must not be able to alter");
            byte[] tag = HmacSha256.Compute(key, message);

            byte[] changedMessage = (byte[])message.Clone();
            changedMessage[3] ^= 0x01;
            byte[] changedKey = (byte[])key.Clone();
            changedKey[0] ^= 0x80;
            byte[] changedTag = (byte[])tag.Clone();
            changedTag[31] ^= 0x01;

            Assert.False(HmacSha256.Verify(key, changedMessage, tag));
            Assert.False(HmacSha256.Verify(changedKey, message, tag));
            Assert.False(HmacSha256.Verify(key, message, changedTag));
        }

        /// <summary>
        /// Proves the HKDF split form (extract then expand) equals the one shot form, that the output length is exact
        /// and that two different labels never produce the same key.
        /// </summary>
        [Fact]
        public void HkdfSha256_SplitMatchesOneShot_AndLabelsSeparateKeys()
        {
            byte[] ikm = RandomNumberGenerator.GetBytes(32);
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] prk = HkdfSha256.Extract(salt, ikm);
            byte[] expanded = new byte[77];
            HkdfSha256.Expand(prk, CryptoBytes.Utf8("AnointedChat/v1/test"), expanded);

            Assert.Equal(expanded, HkdfSha256.DeriveKey(salt, ikm, CryptoBytes.Utf8("AnointedChat/v1/test"), 77));
            Assert.Equal(77, expanded.Length);

            byte[] other = HkdfSha256.DeriveKey(salt, ikm, CryptoBytes.Utf8("AnointedChat/v1/other"), 77);
            Assert.NotEqual(expanded, other);
            Assert.NotEqual(HkdfSha256.Extract(Array.Empty<byte>(), ikm), HkdfSha256.Extract(salt, ikm));
            Assert.Throws<ArgumentOutOfRangeException>(() => HkdfSha256.DeriveKey(salt, ikm, ReadOnlySpan<byte>.Empty, 8161));
        }

        /// <summary>
        /// Proves the ChaCha20 keystream is symmetric, that block counters produce different blocks and that a zero
        /// length input is legal.
        /// </summary>
        [Fact]
        public void ChaCha20_KeystreamIsSymmetricAndCounterDependent()
        {
            byte[] key = RandomNumberGenerator.GetBytes(ChaCha20.KeySize);
            byte[] nonce = RandomNumberGenerator.GetBytes(ChaCha20.NonceSize);
            byte[] plaintext = RandomNumberGenerator.GetBytes(200);

            byte[] ciphertext = ChaCha20.ApplyKeystream(key, 1, nonce, plaintext);
            Assert.NotEqual(plaintext, ciphertext);
            Assert.Equal(plaintext, ChaCha20.ApplyKeystream(key, 1, nonce, ciphertext));

            byte[] otherCounter = ChaCha20.ApplyKeystream(key, 2, nonce, plaintext);
            Assert.NotEqual(ciphertext, otherCounter);
            Assert.Empty(ChaCha20.ApplyKeystream(key, 1, nonce, ReadOnlySpan<byte>.Empty));

            Assert.Throws<ArgumentException>(() => ChaCha20.ApplyKeystream(key.AsSpan(0, 31), 1, nonce, plaintext));
            Assert.Throws<ArgumentException>(() => ChaCha20.ApplyKeystream(key, 1, nonce.AsSpan(0, 11), plaintext));
        }

        /// <summary>
        /// Proves an AEAD message with associated data round trips, that the tag binds the header, and that changing
        /// the ciphertext, tag, nonce or header makes the open fail.
        /// </summary>
        [Fact]
        public void ChaCha20Poly1305_BindsCiphertextTagNonceAndHeader()
        {
            byte[] key = RandomNumberGenerator.GetBytes(ChaCha20Poly1305.KeySize);
            byte[] nonce = RandomNumberGenerator.GetBytes(ChaCha20Poly1305.NonceSize);
            byte[] header = Encoding.UTF8.GetBytes("kind=text;message=7;sender=device-a");
            byte[] body = Encoding.UTF8.GetBytes("hello from Anointed Chat");

            byte[] sealedBytes = ChaCha20Poly1305.Seal(key, nonce, body, header);
            byte[] ciphertext = sealedBytes.AsSpan(0, body.Length).ToArray();
            byte[] tag = sealedBytes.AsSpan(body.Length).ToArray();
            Assert.Equal(body, ChaCha20Poly1305.Open(key, nonce, ciphertext, tag, header));

            byte[] changedCiphertext = (byte[])ciphertext.Clone();
            changedCiphertext[0] ^= 0x01;
            byte[] changedTag = (byte[])tag.Clone();
            changedTag[0] ^= 0x01;
            byte[] changedNonce = (byte[])nonce.Clone();
            changedNonce[11] ^= 0x01;

            Assert.Throws<CryptographicException>(() => ChaCha20Poly1305.Open(key, nonce, changedCiphertext, tag, header));
            Assert.Throws<CryptographicException>(() => ChaCha20Poly1305.Open(key, nonce, ciphertext, changedTag, header));
            Assert.Throws<CryptographicException>(() => ChaCha20Poly1305.Open(key, changedNonce, ciphertext, tag, header));
            Assert.Throws<CryptographicException>(() => ChaCha20Poly1305.Open(key, nonce, ciphertext, tag, Encoding.UTF8.GetBytes("kind=report;message=7;sender=device-a")));
            Assert.False(ChaCha20Poly1305.TryOpen(key, nonce, ciphertext, tag.AsSpan(0, 15), header, out _));
            Assert.True(ChaCha20Poly1305.TryOpen(key, nonce, ciphertext, tag, header, out byte[] opened));
            Assert.Equal(body, opened);
        }

        /// <summary>
        /// Proves Poly1305 authenticates the empty message and a message that is an exact multiple of 16 bytes, and
        /// that its tag changes when either the key or the message changes.
        /// </summary>
        [Fact]
        public void Poly1305_HandlesEmptyAndAlignedMessages()
        {
            byte[] key = RandomNumberGenerator.GetBytes(Poly1305.KeySize);
            byte[] emptyTag = Poly1305.Compute(key, ReadOnlySpan<byte>.Empty);
            byte[] aligned = RandomNumberGenerator.GetBytes(32);
            byte[] alignedTag = Poly1305.Compute(key, aligned);

            Assert.Equal(16, emptyTag.Length);
            Assert.NotEqual(emptyTag, alignedTag);

            byte[] changedKey = (byte[])key.Clone();
            changedKey[0] ^= 0x01;
            Assert.NotEqual(alignedTag, Poly1305.Compute(changedKey, aligned));

            byte[] changedMessage = (byte[])aligned.Clone();
            changedMessage[31] ^= 0x01;
            Assert.NotEqual(alignedTag, Poly1305.Compute(key, changedMessage));
            Assert.Throws<ArgumentException>(() => Poly1305.Compute(key.AsSpan(0, 16), aligned));
        }

        /// <summary>
        /// Proves two X25519 parties agree on the same secret, that the public keys differ, and that a low order
        /// public key is refused instead of producing an all zero secret.
        /// </summary>
        [Fact]
        public void X25519_AgreesOnASecretAndRefusesLowOrderPoints()
        {
            byte[] alicePrivate = X25519.GeneratePrivateKey();
            byte[] bobPrivate = X25519.GeneratePrivateKey();
            byte[] alicePublic = X25519.GetPublicKey(alicePrivate);
            byte[] bobPublic = X25519.GetPublicKey(bobPrivate);

            byte[] aliceSecret = X25519.SharedSecret(alicePrivate, bobPublic);
            byte[] bobSecret = X25519.SharedSecret(bobPrivate, alicePublic);
            Assert.Equal(aliceSecret, bobSecret);
            Assert.NotEqual(alicePublic, bobPublic);

            byte[] lowOrder = new byte[X25519.KeySize];
            Assert.Throws<CryptographicException>(() => X25519.SharedSecret(alicePrivate, lowOrder));
            Assert.False(X25519.TrySharedSecret(alicePrivate, lowOrder, out byte[] none));
            Assert.Empty(none);
            Assert.Throws<ArgumentException>(() => X25519.GetPublicKey(alicePrivate.AsSpan(0, 31)));
        }

        /// <summary>
        /// Proves an Ed25519 signature verifies for its message, fails for another message or key, and that our own
        /// signatures round trip for empty and long messages.
        /// </summary>
        [Fact]
        public void Ed25519_SignsAndVerifiesItsOwnMessages()
        {
            byte[] seed = Ed25519.GenerateSeed();
            byte[] publicKey = Ed25519.GetPublicKey(seed);
            byte[] emptySignature = Ed25519.Sign(seed, ReadOnlySpan<byte>.Empty);
            byte[] longMessage = RandomNumberGenerator.GetBytes(10_000);
            byte[] longSignature = Ed25519.Sign(seed, longMessage);

            Assert.True(Ed25519.TryVerify(publicKey, ReadOnlySpan<byte>.Empty, emptySignature));
            Assert.True(Ed25519.TryVerify(publicKey, longMessage, longSignature));
            Ed25519.Verify(publicKey, longMessage, longSignature);

            Assert.False(Ed25519.TryVerify(publicKey, RandomNumberGenerator.GetBytes(10_000), longSignature));
            Assert.False(Ed25519.TryVerify(Ed25519.GetPublicKey(Ed25519.GenerateSeed()), longMessage, longSignature));
            Assert.False(Ed25519.TryVerify(publicKey, longMessage, longSignature.AsSpan(0, 63)));

            byte[] changedSignature = (byte[])longSignature.Clone();
            changedSignature[40] ^= 0x01;
            Assert.False(Ed25519.TryVerify(publicKey, longMessage, changedSignature));
            Assert.Throws<CryptographicException>(() => Ed25519.Verify(publicKey, longMessage, changedSignature));
            Assert.Throws<ArgumentException>(() => Ed25519.Sign(seed.AsSpan(0, 31), longMessage));
        }

        /// <summary>
        /// Proves the byte helpers round trip hex and base64url, compare in constant time, zero buffers and refuse
        /// malformed base64url.
        /// </summary>
        [Fact]
        public void CryptoBytes_RoundTripsAndValidates()
        {
            byte[] value = { 0x00, 0x01, 0x7f, 0x80, 0xfe, 0xff };
            Assert.Equal("00017f80feff", CryptoBytes.ToHex(value));
            Assert.Equal(value, CryptoBytes.FromHex("00017f80feff"));
            Assert.Equal(value, CryptoBytes.FromBase64Url(CryptoBytes.ToBase64Url(value)));
            Assert.DoesNotContain('=', CryptoBytes.ToBase64Url(value));

            Assert.True(CryptoBytes.FixedTimeEquals(value, value));
            Assert.False(CryptoBytes.FixedTimeEquals(value, value.AsSpan(0, 5)));
            Assert.True(CryptoBytes.IsZero(new byte[4]));
            Assert.False(CryptoBytes.IsZero(value));
            Assert.True(CryptoBytes.IsZero(ReadOnlySpan<byte>.Empty));

            byte[] cleared = (byte[])value.Clone();
            CryptoBytes.Zero(cleared);
            Assert.True(CryptoBytes.IsZero(cleared));
            Assert.Equal(value, CryptoBytes.Concat(value.AsMemory(0, 2), value.AsMemory(2, 4)));
            Assert.Equal("hello", Encoding.UTF8.GetString(CryptoBytes.Utf8("hello")));
            Assert.Throws<FormatException>(() => CryptoBytes.FromBase64Url("abcde"));
        }
    }
}
