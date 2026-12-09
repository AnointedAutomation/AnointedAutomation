// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the message envelope: the round trip for several devices, the skip and error behaviour, and every single
    /// byte mutation named by the format.
    /// </summary>
    public class MessageEnvelopeTests
    {
        /// <summary>
        /// Proves that one envelope decrypts for two devices, one with and one without a one-time prekey, and that both
        /// see the authenticated sender, conversation and content.
        /// </summary>
        [Fact]
        public void EncryptThenDecrypt_TwoRecipientsWithAndWithoutOneTimePrekey_ReturnsSenderAndContent()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipientA = IdentityKeys.FromSeed(Fill(0x11, 32));
            using IdentityKeys recipientB = IdentityKeys.FromSeed(Fill(0x12, 32));
            byte[] content = Encoding.UTF8.GetBytes("hello envelope");
            TestRecipient a = TestRecipient.Create("device-a", recipientA, 1, 7);
            TestRecipient b = TestRecipient.Create("device-b", recipientB, 2, null);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", "sender-device");
            RecipientDevice[] devices = { a.Public, b.Public };

            // Act
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(content, senderIdentity, devices, "conversation-1");
            DecryptedEnvelope decryptedA = MessageEnvelope.Decrypt(envelope.Bytes, "device-a", a.SignedPrekeyPrivate, a.Lookup);
            DecryptedEnvelope decryptedB = MessageEnvelope.Decrypt(envelope.Bytes, "device-b", b.SignedPrekeyPrivate, b.Lookup);

            // Assert
            Assert.Equal(2, envelope.WrappedDeviceIds.Count);
            Assert.Empty(envelope.SkippedDeviceIds);
            Assert.Equal(new[] { "device-a", "device-b" }, envelope.WrappedDeviceIds);
            Assert.Equal(content, decryptedA.Content);
            Assert.Equal(content, decryptedB.Content);
            Assert.Equal("user-1", decryptedA.SenderUserId);
            Assert.Equal("sender-device", decryptedA.SenderDeviceId);
            Assert.Equal("conversation-1", decryptedA.ConversationId);
            Assert.Equal(sender.PublicKey.ToArray(), decryptedA.SenderIdentityKey);
        }

        /// <summary>
        /// Proves that a device with an invalid signed prekey signature is skipped, and that when every device is
        /// skipped encryption throws <see cref="EnvelopeError.NoValidRecipients"/>.
        /// </summary>
        [Fact]
        public void EncryptForDevices_InvalidSignedPrekey_SkipsDeviceOrThrows()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipientA = IdentityKeys.FromSeed(Fill(0x11, 32));
            using IdentityKeys recipientB = IdentityKeys.FromSeed(Fill(0x12, 32));
            TestRecipient a = TestRecipient.Create("device-a", recipientA, 1, null);
            TestRecipient b = TestRecipient.Create("device-b", recipientB, 1, null);
            byte[] badSignature = a.Public.SignedPrekeySignature.ToArray();
            badSignature[0] ^= 0x01;
            RecipientDevice invalidA = new RecipientDevice("device-a", a.Public.IdentityPublicKey, a.Public.SignedPrekeyId, a.Public.SignedPrekeyPublic, badSignature, null, null);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", null);

            // Act
            EncryptedEnvelope mixed = MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, new[] { invalidA, b.Public }, null);
            Action allSkipped = () => MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, new[] { invalidA }, null);

            // Assert
            Assert.Equal(new[] { "device-b" }, mixed.WrappedDeviceIds);
            Assert.Equal(new[] { "device-a" }, mixed.SkippedDeviceIds);
            EnvelopeException error = Assert.Throws<EnvelopeException>(allSkipped);
            Assert.Equal(EnvelopeError.NoValidRecipients, error.Error);
        }

        /// <summary>
        /// Proves that a low order signed prekey and a low order one-time prekey both skip the device instead of
        /// silently falling back to the other key.
        /// </summary>
        [Fact]
        public void EncryptForDevices_LowOrderPrekey_SkipsDevice()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            byte[] zeroPublic = new byte[32];
            byte[] signature = OwnVectors.SignSignedPrekey(recipient, 1, zeroPublic);
            RecipientDevice zeroSignedPrekey = new RecipientDevice("device-a", recipient.PublicKey.ToArray(), 1, zeroPublic, signature, null, null);
            TestRecipient valid = TestRecipient.Create("device-b", recipient, 1, 9);
            RecipientDevice zeroOneTime = new RecipientDevice("device-c", valid.Public.IdentityPublicKey, valid.Public.SignedPrekeyId, valid.Public.SignedPrekeyPublic, valid.Public.SignedPrekeySignature, 9, zeroPublic);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", null);

            // Act
            EncryptedEnvelope first = MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, new[] { zeroSignedPrekey, valid.Public }, null);
            EncryptedEnvelope second = MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, new[] { zeroOneTime, valid.Public }, null);

            // Assert
            Assert.Equal(new[] { "device-a" }, first.SkippedDeviceIds);
            Assert.Equal(new[] { "device-c" }, second.SkippedDeviceIds);
            Assert.Single(first.WrappedDeviceIds);
            Assert.Single(second.WrappedDeviceIds);
        }

        /// <summary>
        /// Proves that decrypting as a device with no entry throws <see cref="EnvelopeError.NoRecipientEntry"/>.
        /// </summary>
        [Fact]
        public void Decrypt_UnknownDevice_ThrowsNoRecipientEntry()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            TestRecipient a = TestRecipient.Create("device-a", recipient, 1, null);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", null);
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, new[] { a.Public }, null);

            // Act
            Action decrypt = () => MessageEnvelope.Decrypt(envelope.Bytes, "device-z", a.SignedPrekeyPrivate, a.Lookup);

            // Assert
            EnvelopeException error = Assert.Throws<EnvelopeException>(decrypt);
            Assert.Equal(EnvelopeError.NoRecipientEntry, error.Error);
        }

        /// <summary>
        /// Proves that an unknown one-time prekey identifier throws
        /// <see cref="EnvelopeError.UnknownOneTimePrekey"/>.
        /// </summary>
        [Fact]
        public void Decrypt_UnknownOneTimePrekey_ThrowsUnknownOneTimePrekey()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            TestRecipient a = TestRecipient.Create("device-a", recipient, 1, 7);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", null);
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, new[] { a.Public }, null);

            // Act
            Action decrypt = () => MessageEnvelope.Decrypt(envelope.Bytes, "device-a", a.SignedPrekeyPrivate, _ => null);

            // Assert
            EnvelopeException error = Assert.Throws<EnvelopeException>(decrypt);
            Assert.Equal(EnvelopeError.UnknownOneTimePrekey, error.Error);
        }

        /// <summary>
        /// Proves each named single-byte change and truncation of a valid two-recipient envelope: the format byte,
        /// ephemeral key, wrapped key, second entry, content nonce, ciphertext and signature each raise their named
        /// error, and every truncation raises an <see cref="EnvelopeException"/>.
        /// </summary>
        [Fact]
        public void Decrypt_MutatedEnvelope_RaisesTheNamedError()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipientA = IdentityKeys.FromSeed(Fill(0x11, 32));
            using IdentityKeys recipientB = IdentityKeys.FromSeed(Fill(0x12, 32));
            TestRecipient a = TestRecipient.Create("device-a", recipientA, 1, 7);
            TestRecipient b = TestRecipient.Create("device-b", recipientB, 1, null);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", "sender-device");
            EncryptedEnvelope valid = MessageEnvelope.EncryptForDevices(Encoding.UTF8.GetBytes("mutate me"), senderIdentity, new[] { a.Public, b.Public }, "c1");
            byte[] bytes = valid.Bytes;
            int firstWrappedKey = WrappedKeyOffset(bytes, 1);
            int secondEntry = EntryOffset(bytes, 2);
            int secondWrappedKey = WrappedKeyOffset(bytes, 2);
            int contentNonceOffset = 1 + 32;
            int ciphertextOffset = CiphertextOffset(bytes);

            // Act and assert
            AssertError(bytes, 0, 0x02, EnvelopeError.UnsupportedFormat, a);
            byte[] zeroEphemeral = bytes.ToArray();
            Array.Clear(zeroEphemeral, 1, 32);
            Action lowOrder = () => MessageEnvelope.Decrypt(zeroEphemeral, "device-a", a.SignedPrekeyPrivate, a.Lookup);
            EnvelopeException lowOrderError = Assert.Throws<EnvelopeException>(lowOrder);
            Assert.Equal(EnvelopeError.LowOrderPoint, lowOrderError.Error);
            AssertError(bytes, firstWrappedKey + 5, 0x01, EnvelopeError.WrapAuthFailed, a);
            AssertError(bytes, secondWrappedKey + 5, 0x01, EnvelopeError.ContentAuthFailed, a);
            AssertError(bytes, contentNonceOffset, 0x01, EnvelopeError.ContentAuthFailed, a);
            AssertError(bytes, ciphertextOffset, 0x01, EnvelopeError.ContentAuthFailed, a);
            AssertError(bytes, bytes.Length - 1, 0x01, EnvelopeError.SignatureInvalid, a);
            AssertError(bytes, secondEntry + 3, 0x01, EnvelopeError.ContentAuthFailed, a);
            for (int length = 0; length < bytes.Length; length++)
            {
                Action truncated = () => MessageEnvelope.Decrypt(bytes.AsSpan(0, length), "device-a", a.SignedPrekeyPrivate, a.Lookup);
                EnvelopeException error = Assert.Throws<EnvelopeException>(truncated);
                Assert.NotEqual(EnvelopeError.None, error.Error);
            }
        }

        /// <summary>
        /// Proves that content above the maximum, an empty recipient list and too many recipients are rejected.
        /// </summary>
        [Fact]
        public void EncryptForDevices_Limits_Throw()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            TestRecipient a = TestRecipient.Create("device-a", recipient, 1, null);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", null);
            byte[] tooLarge = new byte[MessageEnvelope.MaxContentBytes + 1];
            List<RecipientDevice> many = new List<RecipientDevice>();
            for (int index = 0; index < 65; index++)
            {
                many.Add(a.Public);
            }

            // Act
            Action large = () => MessageEnvelope.EncryptForDevices(tooLarge, senderIdentity, new[] { a.Public }, null);
            Action noDevices = () => MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, Array.Empty<RecipientDevice>(), null);
            Action tooMany = () => MessageEnvelope.EncryptForDevices(new byte[1], senderIdentity, many, null);

            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(large);
            EnvelopeException none = Assert.Throws<EnvelopeException>(noDevices);
            Assert.Equal(EnvelopeError.NoValidRecipients, none.Error);
            Assert.Throws<ArgumentException>(tooMany);
        }

        /// <summary>
        /// Proves that a message of exactly <see cref="MessageEnvelope.MaxContentBytes"/> encrypts and decrypts without
        /// touching the thread stack.
        /// </summary>
        [Fact]
        public void EncryptThenDecrypt_MaximumContent_RoundTrips()
        {
            // Arrange
            using IdentityKeys sender = IdentityKeys.FromSeed(Fill(1, 32));
            using IdentityKeys recipient = IdentityKeys.FromSeed(Fill(0x11, 32));
            TestRecipient a = TestRecipient.Create("device-a", recipient, 1, null);
            SenderIdentity senderIdentity = new SenderIdentity(sender, "user-1", null);
            byte[] content = new byte[MessageEnvelope.MaxContentBytes];
            for (int index = 0; index < content.Length; index += 4096)
            {
                content[index] = (byte)(index & 0xff);
            }

            // Act
            EncryptedEnvelope envelope = MessageEnvelope.EncryptForDevices(content, senderIdentity, new[] { a.Public }, "c1");
            DecryptedEnvelope decrypted = MessageEnvelope.Decrypt(envelope.Bytes, "device-a", a.SignedPrekeyPrivate, a.Lookup);

            // Assert
            Assert.Equal(content.Length, decrypted.Content.Length);
            Assert.Equal(content, decrypted.Content);
            Assert.Equal("c1", decrypted.ConversationId);
        }

        /// <summary>
        /// Proves that the committed envelope vector in <c>Own/envelope.json</c> is reproduced byte for byte and that
        /// decrypting it returns the stored content and sender.
        /// </summary>
        [Fact]
        public void EncryptWithFixedRandomness_OwnEnvelopeVector_MatchesAndDecrypts()
        {
            // Arrange
            OwnVectors.WriteAll();
            using JsonDocument document = TestVectors.Load("Own", "envelope.json");
            JsonElement root = document.RootElement;
            byte[] content = TestVectors.FromHex(root.GetProperty("content").GetString()!);
            byte[] senderSeed = TestVectors.FromHex(root.GetProperty("senderSeed").GetString()!);
            byte[] expected = TestVectors.FromHex(root.GetProperty("envelope").GetString()!);
            byte[] ephemeralPrivateKey = TestVectors.FromHex(root.GetProperty("ephemeralScalar").GetString()!);
            byte[] contentKey = TestVectors.FromHex(root.GetProperty("contentKey").GetString()!);
            byte[] contentNonce = TestVectors.FromHex(root.GetProperty("contentNonce").GetString()!);
            List<byte[]> wrapNonces = new List<byte[]>();
            foreach (JsonElement nonce in root.GetProperty("wrapNonces").EnumerateArray())
            {
                wrapNonces.Add(TestVectors.FromHex(nonce.GetString()!));
            }

            List<TestRecipient> recipients = new List<TestRecipient>();
            List<RecipientDevice> devices = new List<RecipientDevice>();
            foreach (JsonElement device in root.GetProperty("devices").EnumerateArray())
            {
                byte[] identitySeed = TestVectors.FromHex(device.GetProperty("identitySeed").GetString()!);
                byte[] signedPrekeyPrivate = TestVectors.FromHex(device.GetProperty("signedPrekeyScalar").GetString()!);
                uint signedPrekeyId = (uint)device.GetProperty("signedPrekeyId").GetInt64();
                uint? oneTimeId = null;
                byte[]? oneTimePrivate = null;
                JsonElement oneTimeElement;
                if (device.TryGetProperty("oneTimePrekeyScalar", out oneTimeElement))
                {
                    oneTimePrivate = TestVectors.FromHex(oneTimeElement.GetString()!);
                    oneTimeId = (uint)device.GetProperty("oneTimePrekeyId").GetInt64();
                }

                TestRecipient recipient = TestRecipient.Create(device.GetProperty("deviceId").GetString()!, IdentityKeys.FromSeed(identitySeed), signedPrekeyId, oneTimeId, signedPrekeyPrivate, oneTimePrivate);
                recipients.Add(recipient);
                devices.Add(recipient.Public);
            }

            using IdentityKeys sender = IdentityKeys.FromSeed(senderSeed);
            SenderIdentity senderIdentity = new SenderIdentity(sender, root.GetProperty("senderUserId").GetString()!, root.GetProperty("senderDeviceId").GetString());
            string conversationId = root.GetProperty("conversationId").GetString()!;
            EncryptRandomness randomness = new EncryptRandomness(ephemeralPrivateKey, contentKey, contentNonce, wrapNonces);

            // Act
            EncryptedEnvelope actual = MessageEnvelope.EncryptForDevices(content, senderIdentity, devices, conversationId, randomness);
            DecryptedEnvelope decrypted = MessageEnvelope.Decrypt(expected, "device-a", recipients[0].SignedPrekeyPrivate, recipients[0].Lookup);

            // Assert
            Assert.Equal(expected, actual.Bytes);
            Assert.Equal(content, decrypted.Content);
            Assert.Equal("user-1", decrypted.SenderUserId);
            Assert.Equal("sender-device", decrypted.SenderDeviceId);
            Assert.Equal("conversation-1", decrypted.ConversationId);
            Assert.Equal(sender.PublicKey.ToArray(), decrypted.SenderIdentityKey);
        }

        private static void AssertError(byte[] valid, int offset, byte value, EnvelopeError expected, TestRecipient recipient, int extraOffset = 0)
        {
            byte[] changed = valid.ToArray();
            changed[offset + extraOffset] ^= value;
            Action decrypt = () => MessageEnvelope.Decrypt(changed, "device-a", recipient.SignedPrekeyPrivate, recipient.Lookup);
            EnvelopeException error = Assert.Throws<EnvelopeException>(decrypt);
            Assert.Equal(expected, error.Error);
        }

        private static int EntryOffset(byte[] envelope, int entryNumber)
        {
            int offset = 1 + 32 + 12;
            int count = BinaryPrimitives.ReadUInt16BigEndian(envelope.AsSpan(offset, 2));
            offset += 2;
            for (int index = 1; index < entryNumber && index <= count; index++)
            {
                int idLength = envelope[offset];
                offset += 1 + idLength;
                int flags = envelope[offset];
                offset += 1;
                if ((flags & 1) != 0)
                {
                    offset += 4;
                }

                offset += 12 + 48;
            }

            return offset;
        }

        private static int WrappedKeyOffset(byte[] envelope, int entryNumber)
        {
            int offset = EntryOffset(envelope, entryNumber);
            int idLength = envelope[offset];
            offset += 1 + idLength;
            int flags = envelope[offset];
            offset += 1;
            if ((flags & 1) != 0)
            {
                offset += 4;
            }

            return offset + 12;
        }

        private static int CiphertextOffset(byte[] envelope)
        {
            int offset = 1 + 32 + 12;
            int count = BinaryPrimitives.ReadUInt16BigEndian(envelope.AsSpan(offset, 2));
            offset += 2;
            for (int index = 0; index < count; index++)
            {
                int idLength = envelope[offset];
                offset += 1 + idLength;
                int flags = envelope[offset];
                offset += 1;
                if ((flags & 1) != 0)
                {
                    offset += 4;
                }

                offset += 12 + 48;
            }

            return offset + 4;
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

        private sealed class TestRecipient
        {
            private TestRecipient(RecipientDevice device, byte[] signedPrekeyPrivate, byte[]? oneTimePrivate, uint? oneTimeId)
            {
                Public = device;
                SignedPrekeyPrivate = signedPrekeyPrivate;
                OneTimePrivate = oneTimePrivate;
                OneTimeId = oneTimeId;
            }

            internal RecipientDevice Public { get; }

            internal byte[] SignedPrekeyPrivate { get; }

            internal byte[]? OneTimePrivate { get; }

            internal uint? OneTimeId { get; }

            internal byte[]? Lookup(uint id)
            {
                if (OneTimeId.HasValue && id == OneTimeId.Value)
                {
                    return OneTimePrivate;
                }

                return null;
            }

            internal static TestRecipient Create(string deviceId, IdentityKeys identity, uint signedPrekeyId, uint? oneTimeId)
            {
                byte[] signedPrekeyPrivate = Fill((byte)(0x40 + signedPrekeyId), 32);
                return Create(deviceId, identity, signedPrekeyId, oneTimeId, signedPrekeyPrivate, oneTimeId.HasValue ? Fill(0x70, 32) : null);
            }

            internal static TestRecipient Create(string deviceId, IdentityKeys identity, uint signedPrekeyId, uint? oneTimeId, byte[] signedPrekeyPrivate, byte[]? oneTimePrivate)
            {
                byte[] signedPrekeyPublic = OwnVectors.PublicKeyFromPrivate(signedPrekeyPrivate);
                byte[] signature = OwnVectors.SignSignedPrekey(identity, signedPrekeyId, signedPrekeyPublic);
                byte[]? oneTimePublic = null;
                if (oneTimePrivate != null)
                {
                    oneTimePublic = OwnVectors.PublicKeyFromPrivate(oneTimePrivate);
                }

                RecipientDevice device = new RecipientDevice(deviceId, identity.PublicKey.ToArray(), signedPrekeyId, signedPrekeyPublic, signature, oneTimeId, oneTimePublic);
                return new TestRecipient(device, signedPrekeyPrivate, oneTimePrivate, oneTimeId);
            }
        }
    }
}
