// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#if DEBUG
using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the zeroing guarantee through the debug-only <c>SecretTrace</c>: after encryption, decryption and backup
    /// sealing return, every pinned secret buffer those operations allocated contains only zero bytes.
    /// </summary>
    public class ZeroingTests
    {
        /// <summary>
        /// Proves that encrypting a message leaves no secret buffer behind.
        /// </summary>
        [Fact]
        public void EncryptForDevices_AfterReturn_ZeroesEverySecretBuffer()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            byte[] signedPrekeyPrivate = Fill(0x41, 32);
            byte[] oneTimePrivate = Fill(0x70, 32);
            byte[] signedPrekeyPublic = OwnVectors.PublicKeyFromPrivate(signedPrekeyPrivate);
            byte[] signature = OwnVectors.SignSignedPrekey(recipient, 1, signedPrekeyPublic);
            RecipientDevice device = new RecipientDevice("device-a", recipient.PublicKey.ToArray(), 1, signedPrekeyPublic, signature, 7, OwnVectors.PublicKeyFromPrivate(oneTimePrivate));
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", "sender-device");
            byte[][] before = SecretTrace.Snapshot();

            // Act
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(new byte[16], senderIdentity, new[] { device }, "c1");
            byte[][] after = SecretTrace.Snapshot();

            // Assert
            Assert.True(envelope.Bytes.Length > 0);
            AssertNewBuffersAreZero(before, after);
        }

        /// <summary>
        /// Proves that decrypting a message leaves no secret buffer behind.
        /// </summary>
        [Fact]
        public void Decrypt_AfterReturn_ZeroesEverySecretBuffer()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            byte[] signedPrekeyPrivate = Fill(0x41, 32);
            byte[] oneTimePrivate = Fill(0x70, 32);
            byte[] signedPrekeyPublic = OwnVectors.PublicKeyFromPrivate(signedPrekeyPrivate);
            byte[] signature = OwnVectors.SignSignedPrekey(recipient, 1, signedPrekeyPublic);
            RecipientDevice device = new RecipientDevice("device-a", recipient.PublicKey.ToArray(), 1, signedPrekeyPublic, signature, 7, OwnVectors.PublicKeyFromPrivate(oneTimePrivate));
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", "sender-device");
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(new byte[16], senderIdentity, new[] { device }, null);
            byte[][] before = SecretTrace.Snapshot();

            // Act
            DecryptedEnvelope decrypted = MessageEnvelope.Decrypt(envelope.Bytes, "device-a", signedPrekeyPrivate, id => id == 7 ? oneTimePrivate : null);
            byte[][] after = SecretTrace.Snapshot();

            // Assert
            Assert.Equal(16, decrypted.Content.Length);
            AssertNewBuffersAreZero(before, after);
        }

        /// <summary>
        /// Proves that sealing a recovery backup leaves no secret buffer behind.
        /// </summary>
        [Fact]
        public void RecoveryBackupSeal_AfterReturn_ZeroesEverySecretBuffer()
        {
            // Arrange
            byte[][] before = SecretTrace.Snapshot();

            // Act
            byte[] sealedBackup = RecoveryBackup.Seal("password", new byte[8]);
            byte[][] after = SecretTrace.Snapshot();

            // Assert
            Assert.True(sealedBackup.Length > 0);
            AssertNewBuffersAreZero(before, after);
        }

        private static void AssertNewBuffersAreZero(byte[][] before, byte[][] after)
        {
            HashSet<byte[]> known = new HashSet<byte[]>(before, ReferenceEqualityComparer.Instance);
            int checkedBuffers = 0;
            uint nonzero = 0;
            foreach (byte[] buffer in after)
            {
                if (known.Contains(buffer))
                {
                    continue;
                }

                checkedBuffers++;
                for (int index = 0; index < buffer.Length; index++)
                {
                    nonzero |= buffer[index];
                }
            }

            Assert.True(checkedBuffers > 0, "The operation allocated no traced secret buffer.");
            Assert.Equal(0U, nonzero);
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
#endif
