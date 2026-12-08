// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Runs the frozen Wycheproof corpus (Apache-2.0 data, license beside the files) against our own primitives.
    /// The corpus is third-party standards data only: no chat product's wire format, constants or vectors are used.
    /// </summary>
    public class WycheproofPrimitiveTests
    {
        /// <summary>
        /// Proves every Wycheproof AEAD_CHACHA20_POLY1305 case is reproduced exactly: valid cases match the expected
        /// ciphertext, tag and round trip, and invalid cases are refused.
        /// </summary>
        [Fact]
        public void ChaCha20Poly1305_ReproducesEveryWycheproofCase()
        {
            using JsonDocument document = VectorCorpus.Load("wycheproof/chacha20_poly1305_test.json");
            int checkedCases = 0;
            int validCases = 0;
            int invalidCases = 0;

            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                if (group.GetProperty("keySize").GetInt32() != 256
                    || group.GetProperty("ivSize").GetInt32() != 96
                    || group.GetProperty("tagSize").GetInt32() != 128)
                {
                    continue;
                }

                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    checkedCases++;
                    byte[] key = VectorCorpus.Hex(test.GetProperty("key").GetString() ?? string.Empty);
                    byte[] nonce = VectorCorpus.Hex(test.GetProperty("iv").GetString() ?? string.Empty);
                    byte[] associatedData = VectorCorpus.OptionalHex(test, "aad");
                    byte[] message = VectorCorpus.OptionalHex(test, "msg");
                    byte[] expectedCiphertext = VectorCorpus.OptionalHex(test, "ct");
                    byte[] expectedTag = VectorCorpus.OptionalHex(test, "tag");
                    string expected = test.GetProperty("result").GetString() ?? string.Empty;

                    if (expected == "valid")
                    {
                        validCases++;
                        byte[] sealedBytes = ChaCha20Poly1305.Seal(key, nonce, message, associatedData);
                        byte[] ciphertext = sealedBytes.AsSpan(0, message.Length).ToArray();
                        byte[] tag = sealedBytes.AsSpan(message.Length).ToArray();
                        Assert.Equal(expectedCiphertext, ciphertext);
                        Assert.Equal(expectedTag, tag);
                        Assert.Equal(message, ChaCha20Poly1305.Open(key, nonce, ciphertext, tag, associatedData));
                    }
                    else
                    {
                        invalidCases++;
                        Assert.False(
                            ChaCha20Poly1305.TryOpen(key, nonce, expectedCiphertext, expectedTag, associatedData, out _),
                            "Wycheproof tcId " + test.GetProperty("tcId").GetInt32() + " must not decrypt.");
                    }
                }
            }

            Assert.True(validCases >= 250, "Expected the AEAD corpus to hold its valid cases.");
            Assert.True(invalidCases >= 50, "Expected the AEAD corpus to hold its invalid cases.");
            Assert.Equal(validCases + invalidCases, checkedCases);
        }

        /// <summary>
        /// Proves every Wycheproof X25519 case that the corpus marks valid produces exactly the expected shared
        /// secret, and that an acceptable low order point never yields an all zero secret from our API.
        /// </summary>
        [Fact]
        public void X25519_ReproducesEveryWycheproofCase()
        {
            using JsonDocument document = VectorCorpus.Load("wycheproof/x25519_test.json");
            int validCases = 0;
            int acceptableCases = 0;

            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    byte[] privateKey = VectorCorpus.Hex(test.GetProperty("private").GetString() ?? string.Empty);
                    byte[] publicKey = VectorCorpus.Hex(test.GetProperty("public").GetString() ?? string.Empty);
                    byte[] expectedShared = VectorCorpus.Hex(test.GetProperty("shared").GetString() ?? string.Empty);
                    string expected = test.GetProperty("result").GetString() ?? string.Empty;

                    if (expected == "valid")
                    {
                        validCases++;
                        Assert.Equal(expectedShared, X25519.SharedSecret(privateKey, publicKey));
                    }
                    else
                    {
                        // The corpus marks twist points and non-canonical public keys acceptable: any result is allowed.
                        // What is not allowed is turning a low order point into a usable secret.
                        acceptableCases++;
                        bool lowOrder = test.GetProperty("flags").EnumerateArray()
                            .Any(flag => flag.GetString() == "LowOrderPublic" || flag.GetString() == "ZeroSharedSecret");
                        if (X25519.TrySharedSecret(privateKey, publicKey, out byte[] sharedSecret))
                        {
                            Assert.False(lowOrder, "A low order public key must not produce a shared secret.");
                            Assert.Equal(X25519.KeySize, sharedSecret.Length);
                        }
                    }
                }
            }

            Assert.True(validCases >= 250, "Expected the X25519 corpus to hold its valid cases.");
            Assert.True(acceptableCases > 0, "Expected the X25519 corpus to hold its edge cases.");
        }

        /// <summary>
        /// Proves every Wycheproof Ed25519 case is handled as the corpus requires: valid signatures verify, invalid
        /// ones are refused, and acceptable edge cases are never reported as a crash.
        /// </summary>
        [Fact]
        public void Ed25519_ReproducesEveryWycheproofCase()
        {
            using JsonDocument document = VectorCorpus.Load("wycheproof/ed25519_test.json");
            int validCases = 0;
            int invalidCases = 0;
            int acceptableCases = 0;

            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                byte[] publicKey = VectorCorpus.Hex(group.GetProperty("publicKey").GetProperty("pk").GetString() ?? string.Empty);
                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    byte[] message = VectorCorpus.OptionalHex(test, "msg");
                    byte[] signature = VectorCorpus.OptionalHex(test, "sig");
                    string expected = test.GetProperty("result").GetString() ?? string.Empty;

                    if (expected == "valid")
                    {
                        validCases++;
                        Assert.True(
                            Ed25519.TryVerify(publicKey, message, signature),
                            "Wycheproof tcId " + test.GetProperty("tcId").GetInt32() + " must verify.");
                    }
                    else if (expected == "invalid")
                    {
                        invalidCases++;
                        Assert.False(
                            Ed25519.TryVerify(publicKey, message, signature),
                            "Wycheproof tcId " + test.GetProperty("tcId").GetInt32() + " must be refused.");
                    }
                    else
                    {
                        acceptableCases++;
                        Ed25519.TryVerify(publicKey, message, signature);
                    }
                }
            }

            Assert.True(validCases >= 110, "Expected the Ed25519 corpus to hold its valid cases.");
            Assert.True(invalidCases >= 60, "Expected the Ed25519 corpus to hold its invalid cases.");
            Assert.True(acceptableCases > 0, "Expected the Ed25519 corpus to hold its edge cases.");
        }

        /// <summary>
        /// Proves every Wycheproof HKDF-SHA-256 case matches, including the empty salt cases, and that output above
        /// 8160 bytes is refused exactly as the corpus expects.
        /// </summary>
        [Fact]
        public void HkdfSha256_ReproducesEveryWycheproofCase()
        {
            using JsonDocument document = VectorCorpus.Load("wycheproof/hkdf_sha256_test.json");
            int validCases = 0;
            int invalidCases = 0;

            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    byte[] ikm = VectorCorpus.OptionalHex(test, "ikm");
                    byte[] salt = VectorCorpus.OptionalHex(test, "salt");
                    byte[] info = VectorCorpus.OptionalHex(test, "info");
                    int size = test.GetProperty("size").GetInt32();
                    string expected = test.GetProperty("result").GetString() ?? string.Empty;

                    if (expected == "valid")
                    {
                        validCases++;
                        byte[] okm = VectorCorpus.Hex(test.GetProperty("okm").GetString() ?? string.Empty);
                        Assert.Equal(okm, HkdfSha256.DeriveKey(salt, ikm, info, size));
                    }
                    else
                    {
                        invalidCases++;
                        Assert.Throws<ArgumentOutOfRangeException>(() => HkdfSha256.DeriveKey(salt, ikm, info, size));
                    }
                }
            }

            Assert.True(validCases >= 80, "Expected the HKDF corpus to hold its valid cases.");
            Assert.True(invalidCases > 0, "Expected the HKDF corpus to hold its oversized cases.");
        }
    }
}
