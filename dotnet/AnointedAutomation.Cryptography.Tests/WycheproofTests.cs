// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the six Wycheproof vector files under the verification policy in <c>Vectors/Wycheproof/NOTICE.md</c>:
    /// X25519, Ed25519, HKDF-SHA-256, AES-GCM and PBKDF2 with HMAC-SHA-256 and HMAC-SHA-512.
    /// </summary>
    public class WycheproofTests
    {
        /// <summary>
        /// Proves every case of <c>Wycheproof/aes_gcm_test.json</c>: the supported parameter sets match, and every other
        /// parameter set is rejected with an argument error or a failed authentication.
        /// </summary>
        [Fact]
        public void AesGcm_WycheproofFile_MatchesVerificationPolicy()
        {
            // Arrange
            using JsonDocument document = TestVectors.Load("Wycheproof", "aes_gcm_test.json");

            // Act and assert
            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                int keySize = group.GetProperty("keySize").GetInt32();
                int ivSize = group.GetProperty("ivSize").GetInt32();
                int tagSize = group.GetProperty("tagSize").GetInt32();
                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    byte[] key = TestVectors.FromHex(test.GetProperty("key").GetString()!);
                    byte[] iv = TestVectors.FromHex(test.GetProperty("iv").GetString()!);
                    byte[] aad = TestVectors.FromHex(test.GetProperty("aad").GetString()!);
                    byte[] message = TestVectors.FromHex(test.GetProperty("msg").GetString()!);
                    byte[] ciphertext = TestVectors.FromHex(test.GetProperty("ct").GetString()!);
                    byte[] tag = TestVectors.FromHex(test.GetProperty("tag").GetString()!);
                    if (keySize != 256 || ivSize != 96 || tagSize != 128)
                    {
                        byte[] destination = new byte[message.Length + 16];
                        Action seal = () => AesGcm256.Seal(key, iv, message, aad, destination);
                        Assert.Throws<ArgumentException>(seal);
                        continue;
                    }

                    byte[] expected = new byte[ciphertext.Length + tag.Length];
                    ciphertext.CopyTo(expected, 0);
                    tag.CopyTo(expected, ciphertext.Length);
                    byte[] opened = new byte[message.Length];
                    bool valid = AesGcm256.TryOpen(key, iv, expected, aad, opened);
                    if (string.Equals(test.GetProperty("result").GetString(), "valid", StringComparison.Ordinal))
                    {
                        byte[] sealedValue = new byte[message.Length + 16];
                        AesGcm256.Seal(key, iv, message, aad, sealedValue);
                        Assert.Equal(expected, sealedValue);
                        Assert.True(valid);
                        Assert.Equal(message, opened);
                    }
                    else
                    {
                        Assert.False(valid);
                    }
                }
            }
        }

        /// <summary>
        /// Proves every case of <c>Wycheproof/ed25519_test.json</c> under the strict verification policy, including the
        /// small order and mixed order acceptable cases.
        /// </summary>
        [Fact]
        public void Ed25519_WycheproofFile_MatchesVerificationPolicy()
        {
            // Arrange
            using JsonDocument document = TestVectors.Load("Wycheproof", "ed25519_test.json");

            // Act and assert
            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                byte[] publicKey = TestVectors.FromHex(group.GetProperty("publicKey").GetProperty("pk").GetString()!);
                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    byte[] message = TestVectors.FromHex(test.GetProperty("msg").GetString()!);
                    byte[] signature = TestVectors.FromHex(test.GetProperty("sig").GetString()!);
                    string result = test.GetProperty("result").GetString()!;
                    bool smallOrder = HasFlag(test, "SmallOrderPublicKey");
                    bool mixedOrder = HasFlag(test, "MixedOrderPublicKey");
                    string identifier = "tcId " + test.GetProperty("tcId").GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + test.GetProperty("comment").GetString();
                    bool verified = Ed25519.VerifyStrict(publicKey, message, signature);
                    if (string.Equals(result, "valid", StringComparison.Ordinal))
                    {
                        Assert.True(verified, identifier);
                    }
                    else if (string.Equals(result, "invalid", StringComparison.Ordinal))
                    {
                        Assert.False(verified, identifier);
                    }
                    else if (smallOrder)
                    {
                        Assert.False(verified, identifier);
                    }
                    else if (!mixedOrder)
                    {
                        Assert.Fail("An acceptable case has an unexpected flag: " + identifier);
                    }
                }
            }
        }

        /// <summary>
        /// Proves every case of <c>Wycheproof/hkdf_sha256_test.json</c>: valid cases match, and a requested output that
        /// is too long is rejected with an argument error.
        /// </summary>
        [Fact]
        public void Hkdf_WycheproofFile_MatchesVerificationPolicy()
        {
            // Arrange
            using JsonDocument document = TestVectors.Load("Wycheproof", "hkdf_sha256_test.json");

            // Act and assert
            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    byte[] ikm = TestVectors.FromHex(test.GetProperty("ikm").GetString()!);
                    byte[] salt = TestVectors.FromHex(test.GetProperty("salt").GetString()!);
                    byte[] info = TestVectors.FromHex(test.GetProperty("info").GetString()!);
                    int size = test.GetProperty("size").GetInt32();
                    string result = test.GetProperty("result").GetString()!;
                    if (string.Equals(result, "invalid", StringComparison.Ordinal))
                    {
                        byte[] oversized = new byte[size];
                        Action derive = () => Hkdf.DeriveSha256(ikm, salt, info, oversized);
                        Assert.Throws<ArgumentException>(derive);
                    }
                    else
                    {
                        byte[] expected = TestVectors.FromHex(test.GetProperty("okm").GetString()!);
                        byte[] actual = new byte[size];
                        Hkdf.DeriveSha256(ikm, salt, info, actual);
                        Assert.Equal(expected, actual);
                    }
                }
            }
        }

        /// <summary>
        /// Proves every case of <c>Wycheproof/pbkdf2_hmacsha256_test.json</c> and
        /// <c>Wycheproof/pbkdf2_hmacsha512_test.json</c> with iteration counts up to one million.
        /// </summary>
        [Fact]
        public void Pbkdf2_WycheproofFiles_MatchVerificationPolicy()
        {
            // Arrange
            string[] files = { "pbkdf2_hmacsha256_test.json", "pbkdf2_hmacsha512_test.json" };

            // Act and assert
            foreach (string file in files)
            {
                using JsonDocument document = TestVectors.Load("Wycheproof", file);
                foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
                {
                    foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                    {
                        byte[] password = TestVectors.FromHex(test.GetProperty("password").GetString()!);
                        byte[] salt = TestVectors.FromHex(test.GetProperty("salt").GetString()!);
                        int iterations = test.GetProperty("iterationCount").GetInt32();
                        int length = test.GetProperty("dkLen").GetInt32();
                        byte[] expected = TestVectors.FromHex(test.GetProperty("dk").GetString()!);
                        byte[] actual = new byte[length];
                        Assert.True(iterations <= 1000000);
                        if (file.Contains("512", StringComparison.Ordinal))
                        {
                            Pbkdf2.DeriveSha512Raw(password, salt, iterations, actual);
                        }
                        else
                        {
                            Pbkdf2.DeriveSha256Raw(password, salt, iterations, actual);
                        }

                        Assert.Equal(expected, actual);
                    }
                }
            }
        }

        /// <summary>
        /// Proves every case of <c>Wycheproof/x25519_test.json</c>: a zero shared secret must fail, and any other case
        /// must return the published secret.
        /// </summary>
        [Fact]
        public void X25519_WycheproofFile_MatchesVerificationPolicy()
        {
            // Arrange
            using JsonDocument document = TestVectors.Load("Wycheproof", "x25519_test.json");

            // Act and assert
            foreach (JsonElement group in document.RootElement.GetProperty("testGroups").EnumerateArray())
            {
                foreach (JsonElement test in group.GetProperty("tests").EnumerateArray())
                {
                    byte[] privateKey = TestVectors.FromHex(test.GetProperty("private").GetString()!);
                    byte[] publicKey = TestVectors.FromHex(test.GetProperty("public").GetString()!);
                    byte[] expected = TestVectors.FromHex(test.GetProperty("shared").GetString()!);
                    byte[] actual = new byte[32];
                    bool agreed = X25519.TryAgree(privateKey, publicKey, actual);
                    string identifier = "tcId " + test.GetProperty("tcId").GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + test.GetProperty("comment").GetString();
                    if (IsAllZero(expected))
                    {
                        Assert.False(agreed, identifier);
                    }
                    else
                    {
                        Assert.True(agreed, identifier);
                        Assert.Equal(expected, actual);
                    }
                }
            }
        }

        /// <summary>
        /// Tells whether a test case carries the named flag.
        /// </summary>
        /// <param name="test">The test case.</param>
        /// <param name="flag">The flag to look for.</param>
        /// <returns>True when the flag is present.</returns>
        private static bool HasFlag(JsonElement test, string flag)
        {
            foreach (JsonElement element in test.GetProperty("flags").EnumerateArray())
            {
                bool matches = string.Equals(element.GetString(), flag, StringComparison.Ordinal);
                if (matches)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAllZero(byte[] bytes)
        {
            uint accumulator = 0;
            for (int index = 0; index < bytes.Length; index++)
            {
                accumulator |= bytes[index];
            }

            return accumulator == 0;
        }
    }
}
