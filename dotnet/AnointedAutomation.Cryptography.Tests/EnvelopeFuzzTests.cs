// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Deterministic fuzz-style tests: random and mutated inputs to the envelope, the blob and the recovery backup
    /// may only decrypt, return false or throw <see cref="EnvelopeException"/>, and may never take a second.
    /// </summary>
    public class EnvelopeFuzzTests
    {
        private const int Iterations = 1000;
        private const int Seed = 12345;

        /// <summary>
        /// Proves that 1000 random byte strings given to <c>BlobCrypto.TryOpen</c> return false.
        /// </summary>
        [Fact]
        public void BlobTryOpen_RandomBytes_ReturnsFalse()
        {
            // Arrange
            Random random = new Random(Seed);
            byte[] key = Fill(0x21, 32);

            // Act and assert
            for (int iteration = 0; iteration < Iterations; iteration++)
            {
                byte[] input = new byte[random.Next(0, 200)];
                random.NextBytes(input);
                Assert.False(BlobCrypto.TryOpen(key, input, ReadOnlySpan<byte>.Empty, out _));
            }
        }

        /// <summary>
        /// Proves that 1000 single-byte mutations of a valid envelope either decrypt to the original content or throw
        /// an <see cref="EnvelopeException"/>, never another exception and never longer than a second.
        /// </summary>
        [Fact]
        public void Decrypt_MutatedEnvelope_DecryptsOrThrowsEnvelopeExceptionQuickly()
        {
            // Arrange
            Random random = new Random(Seed);
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            byte[] signedPrekeyPrivate = Fill(0x41, 32);
            byte[] signedPrekeyPublic = OwnVectors.PublicKeyFromPrivate(signedPrekeyPrivate);
            byte[] signature = OwnVectors.SignSignedPrekey(recipient, 1, signedPrekeyPublic);
            RecipientDevice device = new RecipientDevice("device-a", recipient.PublicKey.ToArray(), 1, signedPrekeyPublic, signature, null, null);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", null);
            byte[] content = Encoding.UTF8.GetBytes("fuzz content");
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(content, senderIdentity, new[] { device }, "c1");

            // Act and assert
            int decrypted = 0;
            int rejected = 0;
            for (int iteration = 0; iteration < Iterations; iteration++)
            {
                byte[] mutated = envelope.Bytes.ToArray();
                int position = random.Next(0, mutated.Length);
                mutated[position] ^= (byte)(1 << random.Next(0, 8));
                long start = Stopwatch.GetTimestamp();
                DecryptedEnvelope? result = null;
                Exception? error = Record.Exception(() => result = MessageEnvelope.Decrypt(mutated, "device-a", signedPrekeyPrivate, _ => null));
                if (error == null)
                {
                    Assert.NotNull(result);
                    Assert.Equal(content, result!.Content);
                    decrypted++;
                }
                else
                {
                    // A mutated envelope must be rejected: this is the expected outcome, counted so the assertion
                    // below proves every iteration ended in exactly one of the two allowed ways.
                    Assert.IsType<EnvelopeException>(error);
                    rejected++;
                }

                double seconds = (Stopwatch.GetTimestamp() - start) / (double)Stopwatch.Frequency;
                Assert.True(seconds < 1.0, "Decrypt of a mutated envelope took " + seconds.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " seconds.");
            }

            Assert.True(decrypted < Iterations, "Every mutation decrypted; the envelope is not authenticated.");
            Assert.Equal(Iterations, decrypted + rejected);
        }

        /// <summary>
        /// Proves that 1000 random byte strings given to <c>Decrypt</c> each throw an
        /// <see cref="EnvelopeException"/> and finish in under a second.
        /// </summary>
        [Fact]
        public void Decrypt_RandomBytes_ThrowsOnlyEnvelopeExceptionQuickly()
        {
            // Arrange
            Random random = new Random(Seed);
            byte[] signedPrekeyPrivate = Fill(0x41, 32);

            // Act and assert
            for (int iteration = 0; iteration < Iterations; iteration++)
            {
                byte[] input = new byte[random.Next(0, 400)];
                random.NextBytes(input);
                long start = Stopwatch.GetTimestamp();
                Action decrypt = () => MessageEnvelope.Decrypt(input, "device-a", signedPrekeyPrivate, _ => null);
                Assert.Throws<EnvelopeException>(decrypt);
                double seconds = (Stopwatch.GetTimestamp() - start) / (double)Stopwatch.Frequency;
                Assert.True(seconds < 1.0, "Decrypt of random input took " + seconds.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " seconds.");
            }
        }

        /// <summary>
        /// Proves that random short inputs and mutated valid backups given to <c>RecoveryBackup.TryOpen</c> return
        /// false instead of throwing.
        /// </summary>
        [Fact]
        public void RecoveryBackupTryOpen_RandomAndMutatedInputs_ReturnsFalse()
        {
            // Arrange
            Random random = new Random(Seed);
            byte[] valid = RecoveryBackup.Seal("password", TestVectors.FromHex("01020304"));

            // Act and assert
            for (int iteration = 0; iteration < Iterations; iteration++)
            {
                byte[] input = new byte[random.Next(0, 44)];
                random.NextBytes(input);
                Assert.False(RecoveryBackup.TryOpen("password", input, out _));
            }

            for (int iteration = 0; iteration < 5; iteration++)
            {
                byte[] mutated = valid.ToArray();
                int position = random.Next(0, mutated.Length);
                mutated[position] ^= 0x01;
                Assert.False(RecoveryBackup.TryOpen("password", mutated, out _));
            }
        }

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }
    }
}
