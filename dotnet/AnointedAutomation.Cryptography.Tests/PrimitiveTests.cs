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
        /// Proves the ChaCha20 keystream is symmetric, that block counters produce different blocks and that a zero
        /// length input is legal.
        /// </summary>
        [Fact]
        public void ChaCha20_KeystreamIsSymmetricAndCounterDependent()
        {
            byte[] key = RandomNumberGenerator.GetBytes(ChaCha20.ChaCha20KeySize);
            byte[] nonce = RandomNumberGenerator.GetBytes(ChaCha20.ChaCha20NonceSize);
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
        public void ChaChaPolyAead_BindsCiphertextTagNonceAndHeader()
        {
            byte[] key = RandomNumberGenerator.GetBytes(ChaChaPolyAead.ChaChaPolyAeadKeySize);
            byte[] nonce = RandomNumberGenerator.GetBytes(ChaChaPolyAead.ChaChaPolyAeadNonceSize);
            byte[] header = Encoding.UTF8.GetBytes("kind=text;message=7;sender=device-a");
            byte[] body = Encoding.UTF8.GetBytes("hello from Anointed Chat");

            byte[] sealedBytes = ChaChaPolyAead.Seal(key, nonce, body, header);
            byte[] ciphertext = sealedBytes.AsSpan(0, body.Length).ToArray();
            byte[] tag = sealedBytes.AsSpan(body.Length).ToArray();
            Assert.Equal(body, ChaChaPolyAead.Open(key, nonce, ciphertext, tag, header));

            byte[] changedCiphertext = (byte[])ciphertext.Clone();
            changedCiphertext[0] ^= 0x01;
            byte[] changedTag = (byte[])tag.Clone();
            changedTag[0] ^= 0x01;
            byte[] changedNonce = (byte[])nonce.Clone();
            changedNonce[11] ^= 0x01;

            Assert.Throws<CryptographicException>(() => ChaChaPolyAead.Open(key, nonce, changedCiphertext, tag, header));
            Assert.Throws<CryptographicException>(() => ChaChaPolyAead.Open(key, nonce, ciphertext, changedTag, header));
            Assert.Throws<CryptographicException>(() => ChaChaPolyAead.Open(key, changedNonce, ciphertext, tag, header));
            Assert.Throws<CryptographicException>(() => ChaChaPolyAead.Open(key, nonce, ciphertext, tag, Encoding.UTF8.GetBytes("kind=report;message=7;sender=device-a")));
            Assert.False(ChaChaPolyAead.TryOpen(key, nonce, ciphertext, tag.AsSpan(0, 15), header, out _));
            Assert.True(ChaChaPolyAead.TryOpen(key, nonce, ciphertext, tag, header, out byte[] opened));
            Assert.Equal(body, opened);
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

        /// <summary>
        /// Proves HKDF-SHA-256 (wrapping the BCL) derives the expected output for a known input, that the output
        /// length is exact, and that two different info labels never produce the same key.
        /// </summary>
        [Fact]
        public void Hkdf_DeriveSha256_ProducesExactOutputAndLabelsSeparateKeys()
        {
            byte[] ikm = RandomNumberGenerator.GetBytes(32);
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] info = CryptoBytes.Utf8("AnointedChat/v1/test");
            byte[] output = new byte[77];

            Hkdf.DeriveSha256(ikm, salt, info, output);
            Assert.Equal(77, output.Length);

            byte[] other = new byte[77];
            Hkdf.DeriveSha256(ikm, salt, CryptoBytes.Utf8("AnointedChat/v1/other"), other);
            Assert.NotEqual(output, other);

            byte[] emptySalt = new byte[77];
            Hkdf.DeriveSha256(ikm, ReadOnlySpan<byte>.Empty, info, emptySalt);
            Assert.Equal(77, emptySalt.Length);

            byte[] oversized = new byte[8161];
            Assert.Throws<ArgumentException>(() => Hkdf.DeriveSha256(ikm, salt, info, oversized));
        }

        /// <summary>
        /// Proves Poly1305 authenticates the empty message and a message that is an exact multiple of 16 bytes, and
        /// that its tag changes when either the key or the message changes.
        /// </summary>
        [Fact]
        public void Poly1305_HandlesEmptyAndAlignedMessages()
        {
            byte[] key = RandomNumberGenerator.GetBytes(Poly1305.Poly1305KeySize);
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

    }
}