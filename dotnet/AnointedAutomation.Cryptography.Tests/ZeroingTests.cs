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

        /// <summary>
        /// Proves that disposing a channel keyring zeroes every key it held.
        /// </summary>
        [Fact]
        public void ChannelKeyringDispose_AfterReturn_ZeroesEveryKey()
        {
            // Arrange
            ChannelKeyring keyring = new ChannelKeyring();
            byte[][] before = SecretTrace.Snapshot();
            keyring.Set(1, Fill(0x01, 32), 0);
            keyring.Set(2, Fill(0x02, 32), 0);
            byte[] bytes = keyring.ToBytes();
            byte[][] after = SecretTrace.Snapshot();

            // Act
            keyring.Dispose();

            // Assert
            Assert.True(bytes.Length > 0);
            AssertNewBuffersAreZero(before, after);
        }

        /// <summary>
        /// Proves that pruning a channel keyring zeroes every removed key and keeps the newest key readable.
        /// </summary>
        [Fact]
        public void ChannelKeyringPrune_AfterReturn_ZeroesRemovedKeys()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();
            byte[][] before = SecretTrace.Snapshot();
            for (uint epoch = 1; epoch <= 7; epoch++)
            {
                keyring.Set(epoch, Fill((byte)epoch, 32), 0);
            }
            byte[][] after = SecretTrace.Snapshot();

            // Act
            keyring.Prune(31 * 86400);

            // Assert
            HashSet<byte[]> known = new HashSet<byte[]>(before, ReferenceEqualityComparer.Instance);
            List<byte[]> keys = new List<byte[]>();
            foreach (byte[] buffer in after)
            {
                if (known.Contains(buffer) == false)
                {
                    keys.Add(buffer);
                }
            }

            Assert.Equal(7, keys.Count);
            for (int index = 0; index < 6; index++)
            {
                Assert.Equal(0U, OrBytes(keys[index]));
            }
            Assert.NotEqual(0U, OrBytes(keys[6]));
        }

        /// <summary>
        /// Proves that encrypting a channel message leaves no secret buffer behind.
        /// </summary>
        [Fact]
        public void ChannelEncrypt_AfterReturn_ZeroesEverySecretBuffer()
        {
            // Arrange
            using ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(1, Fill(0x21, 32), 0);
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(0x01, 32));
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", "device-a");
            byte[][] before = SecretTrace.Snapshot();

            // Act
            byte[] wire = ChannelCrypto.Encrypt(new byte[8], "channel", keyring, senderIdentity);
            byte[][] after = SecretTrace.Snapshot();

            // Assert
            Assert.True(wire.Length > 0);
            AssertNewBuffersAreZero(before, after);
        }

        /// <summary>
        /// Proves that sealing a stream backup leaves no secret buffer behind.
        /// </summary>
        [Fact]
        public void BackupContainerSeal_AfterReturn_ZeroesEverySecretBuffer()
        {
            // Arrange
            using System.IO.MemoryStream source = new System.IO.MemoryStream(new byte[8], false);
            using System.IO.MemoryStream destination = new System.IO.MemoryStream();
            byte[][] before = SecretTrace.Snapshot();

            // Act
            BackupContainer.Seal(source, destination, "password");
            byte[][] after = SecretTrace.Snapshot();

            // Assert
            Assert.True(destination.Length > 0);
            AssertNewBuffersAreZero(before, after);
        }

        /// <summary>
        /// Proves that when the sender signature fails to verify, the decrypted content copy is zeroed rather than left
        /// on the heap, even though the copy is made before <c>Ed25519.VerifyStrict</c> runs.
        /// </summary>
        [Fact]
        public void Decrypt_WithForgedSignature_ZeroesTheDecryptedContentCopy()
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
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(Fill(0x5A, 16), senderIdentity, new[] { device }, null);
            byte[] forged = (byte[])envelope.Bytes.Clone();
            forged[forged.Length - 1] ^= 0x01;
            byte[][] before = SecretTrace.Snapshot();

            // Act
            EnvelopeException error = Assert.Throws<EnvelopeException>(() => MessageEnvelope.Decrypt(forged, "device-a", signedPrekeyPrivate, id => id == 7 ? oneTimePrivate : null));
            byte[][] after = SecretTrace.Snapshot();

            // Assert
            Assert.Equal(EnvelopeError.SignatureInvalid, error.Error);
            AssertNewBuffersAreZero(before, after);
        }

        /// <summary>
        /// Proves that the content returned on the success path is the pinned secret buffer the trace records, which is
        /// what lets the caller zero it.
        /// </summary>
        [Fact]
        public void Decrypt_AfterReturn_ReturnsAPinnedContentCopy()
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
            byte[] content = Fill(0x5A, 16);
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(content, senderIdentity, new[] { device }, null);

            // Act
            DecryptedEnvelope decrypted = MessageEnvelope.Decrypt(envelope.Bytes, "device-a", signedPrekeyPrivate, id => id == 7 ? oneTimePrivate : null);
            byte[][] traced = SecretTrace.Snapshot();

            // Assert
            Assert.Equal(content, decrypted.Content);
            Assert.True(Array.Exists(traced, buffer => ReferenceEquals(buffer, decrypted.Content)), "The returned content is not a traced pinned buffer.");
        }

        private static uint OrBytes(byte[] buffer)
        {
            uint value = 0;
            for (int index = 0; index < buffer.Length; index++)
            {
                value |= buffer[index];
            }

            return value;
        }

        internal static void AssertNewBuffersAreZero(byte[][] before, byte[][] after)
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
