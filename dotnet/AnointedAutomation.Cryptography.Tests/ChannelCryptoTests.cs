// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>Proves group channel messages round trip and refuse every alteration, replay and forgery.</summary>
    public class ChannelCryptoTests
    {
        private static readonly byte[] ChannelKey = Fill(0x21, 32);
        private static readonly byte[] OtherKey = Fill(0x22, 32);
        private static readonly byte[] SenderSeed = Fill(0x01, 32);
        private static readonly byte[] Content = Encoding.UTF8.GetBytes("channel content");
        private const string ChannelId = "party:42";

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static ChannelKeyring Keyring(uint epoch, byte[] key)
        {
            ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(epoch, key, 1000);
            return keyring;
        }

        private static byte[] Encrypt(ChannelKeyring keyring, IdentityKeys sender, byte[] content)
        {
            return ChannelCrypto.Encrypt(content, ChannelId, keyring, new SenderIdentity(sender, "user-1", "device-a"));
        }

        /// <summary>Proves encrypting then decrypting returns the original content and the sender header.</summary>
        [Fact]
        public void Encrypt_ThenDecrypt_ReturnsContentAndHeader()
        {
            // Arrange
            using ChannelKeyring keyring = Keyring(3, ChannelKey);
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            ReplayLedger ledger = new ReplayLedger();

            // Act
            byte[] wire = Encrypt(keyring, sender, Content);
            ChannelOpenResult result = ChannelCrypto.Decrypt(wire, ChannelId, keyring, sender.PublicKey, ledger, 1000);
            bool headerRead = ChannelCrypto.TryReadHeader(wire, out ChannelHeader? header);

            // Assert
            Assert.Equal(ChannelError.None, result.Error);
            Assert.Equal(Content, result.Content);
            Assert.True(headerRead);
            Assert.NotNull(header);
            Assert.Equal(3u, header!.Epoch);
            Assert.Equal("user-1", header.SenderUserId);
            Assert.Equal("device-a", header.SenderDeviceId);
            Assert.Equal(16, header.MessageId.Length);
        }

        /// <summary>Proves a second decrypt of the same wire returns Replay.</summary>
        [Fact]
        public void Decrypt_SameWireTwice_ReturnsReplay()
        {
            // Arrange
            using ChannelKeyring keyring = Keyring(1, ChannelKey);
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            ReplayLedger ledger = new ReplayLedger();
            byte[] wire = Encrypt(keyring, sender, Content);
            Assert.Equal(ChannelError.None, ChannelCrypto.Decrypt(wire, ChannelId, keyring, sender.PublicKey, ledger, 1000).Error);

            // Act
            ChannelOpenResult second = ChannelCrypto.Decrypt(wire, ChannelId, keyring, sender.PublicKey, ledger, 1000);

            // Assert
            Assert.Equal(ChannelError.Replay, second.Error);
            Assert.Empty(second.Content);
        }

        /// <summary>Proves another channel id, another epoch key and a wrong sender key are all refused.</summary>
        [Fact]
        public void Decrypt_WrongChannelEpochKeyOrSender_ReturnsError()
        {
            // Arrange
            using ChannelKeyring keyring = Keyring(1, ChannelKey);
            using ChannelKeyring otherEpochKey = Keyring(1, OtherKey);
            using ChannelKeyring missingEpoch = Keyring(2, ChannelKey);
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            using IdentityKeys impostor = IdentityKeys.FromSeed(Fill(0x02, 32));
            ReplayLedger ledger = new ReplayLedger();
            byte[] wire = Encrypt(keyring, sender, Content);

            // Act
            ChannelOpenResult wrongChannel = ChannelCrypto.Decrypt(wire, "party:other", keyring, sender.PublicKey, ledger, 1000);
            ChannelOpenResult wrongKey = ChannelCrypto.Decrypt(wire, ChannelId, otherEpochKey, sender.PublicKey, ledger, 1000);
            ChannelOpenResult wrongEpoch = ChannelCrypto.Decrypt(wire, ChannelId, missingEpoch, sender.PublicKey, ledger, 1000);
            ChannelOpenResult wrongSender = ChannelCrypto.Decrypt(wire, ChannelId, keyring, impostor.PublicKey, ledger, 1000);

            // Assert
            Assert.Equal(ChannelError.SignatureInvalid, wrongChannel.Error);
            Assert.Equal(ChannelError.ContentAuthFailed, wrongKey.Error);
            Assert.Equal(ChannelError.UnknownEpoch, wrongEpoch.Error);
            Assert.Equal(ChannelError.SignatureInvalid, wrongSender.Error);
        }

        /// <summary>Proves changing one bit anywhere in the wire returns an error, never None.</summary>
        [Fact]
        public void Decrypt_AnySingleBitFlip_ReturnsError()
        {
            // Arrange
            using ChannelKeyring keyring = Keyring(1, ChannelKey);
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            ReplayLedger ledger = new ReplayLedger();
            byte[] wire = Encrypt(keyring, sender, Content);
            int failures = 0;

            // Act
            for (int position = 0; position < wire.Length; position++)
            {
                for (int bit = 0; bit < 8; bit++)
                {
                    byte[] changed = wire.AsSpan().ToArray();
                    changed[position] ^= (byte)(1 << bit);
                    ChannelOpenResult result = ChannelCrypto.Decrypt(changed, ChannelId, keyring, sender.PublicKey, ledger, 1000);
                    if (result.Error == ChannelError.None)
                    {
                        failures++;
                    }
                }
            }

            // Assert
            Assert.Equal(0, failures);
        }

        /// <summary>Proves truncating the wire at every length returns Malformed and never throws.</summary>
        [Fact]
        public void Decrypt_TruncatedAtEveryLength_ReturnsMalformed()
        {
            // Arrange
            using ChannelKeyring keyring = Keyring(1, ChannelKey);
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            ReplayLedger ledger = new ReplayLedger();
            byte[] wire = Encrypt(keyring, sender, Content);
            int wrong = 0;

            // Act
            for (int length = 0; length < wire.Length; length++)
            {
                ChannelOpenResult result = ChannelCrypto.Decrypt(wire.AsSpan(0, length), ChannelId, keyring, sender.PublicKey, ledger, 1000);
                if (result.Error != ChannelError.Malformed)
                {
                    wrong++;
                }
            }

            // Assert
            Assert.Equal(0, wrong);
        }

        /// <summary>Proves a wire with another format byte returns UnsupportedFormat.</summary>
        [Fact]
        public void Decrypt_UnknownFormat_ReturnsUnsupportedFormat()
        {
            // Arrange
            using ChannelKeyring keyring = Keyring(1, ChannelKey);
            using IdentityKeys sender = IdentityKeys.FromSeed(SenderSeed);
            ReplayLedger ledger = new ReplayLedger();
            byte[] wire = Encrypt(keyring, sender, Content);
            wire[0] = 0x02;

            // Act
            ChannelOpenResult result = ChannelCrypto.Decrypt(wire, ChannelId, keyring, sender.PublicKey, ledger, 1000);

            // Assert
            Assert.Equal(ChannelError.UnsupportedFormat, result.Error);
        }

        /// <summary>Proves TryReadHeader refuses a malformed wire and never throws.</summary>
        [Fact]
        public void TryReadHeader_MalformedWire_ReturnsFalse()
        {
            // Arrange
            byte[] empty = Array.Empty<byte>();
            byte[] random = Fill(0x5A, 200);

            // Act
            bool emptyRead = ChannelCrypto.TryReadHeader(empty, out ChannelHeader? emptyHeader);
            bool randomRead = ChannelCrypto.TryReadHeader(random, out ChannelHeader? randomHeader);

            // Assert
            Assert.False(emptyRead);
            Assert.Null(emptyHeader);
            Assert.False(randomRead);
            Assert.Null(randomHeader);
        }

        /// <summary>
        /// Proves the committed channel message vector in <c>Own/channel-message.json</c> reproduces the wire byte for
        /// byte and decrypts to its content.
        /// </summary>
        [Fact]
        public void EncryptWithRandomness_OwnVector_MatchesWireAndDecrypts()
        {
            // Arrange
            OwnVectors.WriteAll();
            using JsonDocument document = TestVectors.Load("Own", "channel-message.json");
            JsonElement root = document.RootElement;
            byte[] channelKey = TestVectors.FromHex(root.GetProperty("channelKey").GetString()!);
            uint epoch = (uint)root.GetProperty("epoch").GetInt64();
            long created = root.GetProperty("createdUnixSeconds").GetInt64();
            string channelId = root.GetProperty("channelId").GetString()!;
            byte[] content = TestVectors.FromHex(root.GetProperty("content").GetString()!);
            byte[] nonce = TestVectors.FromHex(root.GetProperty("nonce").GetString()!);
            byte[] messageId = TestVectors.FromHex(root.GetProperty("messageId").GetString()!);
            byte[] senderSeed = TestVectors.FromHex(root.GetProperty("senderSeed").GetString()!);
            string senderUserId = root.GetProperty("senderUserId").GetString()!;
            string senderDeviceId = root.GetProperty("senderDeviceId").GetString()!;
            byte[] expectedWire = TestVectors.FromHex(root.GetProperty("wire").GetString()!);
            using ChannelKeyring keyring = new ChannelKeyring();
            keyring.Set(epoch, channelKey, created);
            using IdentityKeys sender = IdentityKeys.FromSeed(senderSeed);
            ReplayLedger ledger = new ReplayLedger();

            // Act
            byte[] actualWire = ChannelCrypto.EncryptWithRandomness(content, channelId, keyring, new SenderIdentity(sender, senderUserId, senderDeviceId), nonce, messageId);
            ChannelOpenResult opened = ChannelCrypto.Decrypt(expectedWire, channelId, keyring, sender.PublicKey, ledger, created);

            // Assert
            Assert.Equal(expectedWire, actualWire);
            Assert.Equal(ChannelError.None, opened.Error);
            Assert.Equal(content, opened.Content);
        }
    }
}
