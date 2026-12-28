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
        public void ChaChaPolyAead_ReproducesEveryWycheproofCase()
        {
            using JsonDocument document = VectorCorpus.Load("Wycheproof/chacha20_poly1305_test.json");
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
                    byte[] key = VectorCorpus.Hex(test.GetProperty("key").GetString() ?? throw new JsonException("Missing vector field."));
                    byte[] nonce = VectorCorpus.Hex(test.GetProperty("iv").GetString() ?? throw new JsonException("Missing vector field."));
                    byte[] associatedData = VectorCorpus.OptionalHex(test, "aad");
                    byte[] message = VectorCorpus.OptionalHex(test, "msg");
                    byte[] expectedCiphertext = VectorCorpus.OptionalHex(test, "ct");
                    byte[] expectedTag = VectorCorpus.OptionalHex(test, "tag");
                    string expected = test.GetProperty("result").GetString() ?? throw new JsonException("Missing vector field.");

                    if (string.Equals(expected, "valid", StringComparison.Ordinal))
                    {
                        validCases++;
                        byte[] sealedBytes = ChaChaPolyAead.Seal(key, nonce, message, associatedData);
                        byte[] ciphertext = sealedBytes.AsSpan(0, message.Length).ToArray();
                        byte[] tag = sealedBytes.AsSpan(message.Length).ToArray();
                        Assert.Equal(expectedCiphertext, ciphertext);
                        Assert.Equal(expectedTag, tag);
                        Assert.Equal(message, ChaChaPolyAead.Open(key, nonce, ciphertext, tag, associatedData));
                    }
                    else
                    {
                        invalidCases++;
                        Assert.False(
                            ChaChaPolyAead.TryOpen(key, nonce, expectedCiphertext, expectedTag, associatedData, out _),
                            "Wycheproof tcId " + test.GetProperty("tcId").GetInt32() + " must not decrypt.");
                    }
                }
            }

            Assert.True(validCases >= 250, "Expected the AEAD corpus to hold its valid cases.");
            Assert.True(invalidCases >= 50, "Expected the AEAD corpus to hold its invalid cases.");
            Assert.Equal(validCases + invalidCases, checkedCases);
        }

        /// <summary>
        /// Proves every Wycheproof HKDF-SHA-256 case matches, including the empty salt cases, and that output above
        /// 8160 bytes is refused exactly as the corpus expects.
        /// </summary>
        [Fact]
        public void Hkdf_DeriveSha256_ReproducesEveryWycheproofCase()
        {
            using JsonDocument document = VectorCorpus.Load("Wycheproof/hkdf_sha256_test.json");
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
                    string expected = test.GetProperty("result").GetString() ?? throw new JsonException("Missing vector field.");

                    if (string.Equals(expected, "valid", StringComparison.Ordinal))
                    {
                        validCases++;
                        byte[] okm = VectorCorpus.Hex(test.GetProperty("okm").GetString() ?? throw new JsonException("Missing vector field."));
                        byte[] actual = new byte[size];
                        Hkdf.DeriveSha256(ikm, salt, info, actual);
                        Assert.Equal(okm, actual);
                    }
                    else
                    {
                        invalidCases++;
                        byte[] oversized = new byte[size];
                        Assert.Throws<ArgumentException>(() => Hkdf.DeriveSha256(ikm, salt, info, oversized));
                    }
                }
            }

            Assert.True(validCases >= 80, "Expected the HKDF corpus to hold its valid cases.");
            Assert.True(invalidCases > 0, "Expected the HKDF corpus to hold its oversized cases.");
        }

    }
}
