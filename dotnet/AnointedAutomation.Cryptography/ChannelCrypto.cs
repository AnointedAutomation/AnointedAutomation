// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Unicode;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Group channel messages: AES-256-GCM content under the newest keyring epoch, with the channel, epoch, nonce,
    /// sender and message id bound to the ciphertext as associated data and the whole authenticated header signed by
    /// the sender's Ed25519 identity. A replay ledger makes a second open of the same wire fail.
    /// </summary>
    public static class ChannelCrypto
    {
        /// <summary>
        /// The only format byte this library writes.
        /// </summary>
        public const byte Format = 0x01;

        private const int KeyLength = 32;
        private const int MaximumContentLength = int.MaxValue - 1024;

        /// <summary>
        /// The length, in bytes, of a channel message id.
        /// </summary>
        public const int MessageIdLength = 16;
        private const int NonceLength = 12;

        /// <summary>
        /// The length, in bytes, of the sender signature.
        /// </summary>
        public const int SignatureLength = Ed25519.SignatureLength;
        private const int TagLength = 16;
        private static readonly byte[] AadLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.Channel.Aad");
        private static readonly byte[] SignatureLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.Channel.Signature");

        /// <summary>
        /// Decrypts a channel message. The checks run in order: structure, format, key for the epoch, sender signature,
        /// AES-GCM, and finally the replay ledger, so only an authentic message can enter the ledger.
        /// </summary>
        /// <param name="wire">The channel message bytes.</param>
        /// <param name="channelId">The channel identifier the message was written for.</param>
        /// <param name="keyring">The keyring holding the message epoch key.</param>
        /// <param name="senderIdentityPublicKey">The 32 byte identity public key of the claimed sender.</param>
        /// <param name="ledger">The replay ledger.</param>
        /// <param name="nowUnixSeconds">The current time in Unix seconds.</param>
        /// <returns>The content on success, otherwise the error that stopped the checks.</returns>
        public static ChannelOpenResult Decrypt(ReadOnlySpan<byte> wire, string channelId, ChannelKeyring keyring, ReadOnlySpan<byte> senderIdentityPublicKey, ReplayLedger ledger, long nowUnixSeconds)
        {
            ArgumentNullException.ThrowIfNull(keyring);
            ArgumentNullException.ThrowIfNull(ledger);
            byte[] channelBytes = VoiceKeys.EncodeChannelId(channelId);
            try
            {
                ParsedMessage? parsed = Parse(wire);
                if (parsed == null)
                {
                    return ChannelOpenResult.Failure(ChannelError.Malformed);
                }

                if (parsed.WireFormat != Format)
                {
                    return ChannelOpenResult.Failure(ChannelError.UnsupportedFormat);
                }

                byte[] key = SecretBuffer.Allocate(KeyLength);
                if (!keyring.TryGetKey(parsed.Epoch, key))
                {
                    CryptographicOperations.ZeroMemory(key);
                    return ChannelOpenResult.Failure(ChannelError.UnknownEpoch);
                }

                try
                {
                    byte[] signatureMessage = BuildSignatureMessage(channelBytes, parsed.PrefixBeforeSignature);
                    bool signatureValid;
                    try
                    {
                        signatureValid = Ed25519.VerifyStrict(senderIdentityPublicKey, signatureMessage, parsed.Signature);
                    }
                    finally
                    {
                        CryptographicOperations.ZeroMemory(signatureMessage);
                    }

                    if (!signatureValid)
                    {
                        return ChannelOpenResult.Failure(ChannelError.SignatureInvalid);
                    }

                    byte[] content = SecretBuffer.Allocate(parsed.CiphertextLength);
                    bool opened = false;
                    try
                    {
                        byte[] aad = BuildAad(channelBytes, parsed.PrefixBeforeCiphertext);
                        try
                        {
                            if (!AesGcm256.TryOpen(key, parsed.Nonce, parsed.CiphertextAndTag, aad, content))
                            {
                                return ChannelOpenResult.Failure(ChannelError.ContentAuthFailed);
                            }
                        }
                        finally
                        {
                            CryptographicOperations.ZeroMemory(aad);
                        }

                        opened = ledger.Claim(channelId, parsed.SenderUserId, parsed.SenderDeviceId, parsed.MessageId, nowUnixSeconds);
                        if (!opened)
                        {
                            return ChannelOpenResult.Failure(ChannelError.Replay);
                        }

                        ChannelOpenResult result = new ChannelOpenResult(ChannelError.None, content);
                        content = Array.Empty<byte>();
                        return result;
                    }
                    finally
                    {
                        if (content.Length > 0 && !opened)
                        {
                            CryptographicOperations.ZeroMemory(content);
                        }
                    }
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(channelBytes);
            }
        }

        /// <summary>
        /// Encrypts content for a channel with the newest keyring key, a fresh nonce and a fresh random message id.
        /// </summary>
        /// <param name="content">The content to encrypt.</param>
        /// <param name="channelId">The channel identifier, 1 to 255 UTF-8 bytes.</param>
        /// <param name="keyring">The keyring holding the newest epoch key.</param>
        /// <param name="sender">The sending identity, user and device.</param>
        /// <returns>The channel message wire bytes.</returns>
        /// <exception cref="ArgumentException">The channel id or sender identifiers are invalid, or the content is too long.</exception>
        /// <exception cref="InvalidOperationException">The keyring is empty.</exception>
        public static byte[] Encrypt(ReadOnlySpan<byte> content, string channelId, ChannelKeyring keyring, SenderIdentity sender)
        {
            ArgumentNullException.ThrowIfNull(keyring);
            ArgumentNullException.ThrowIfNull(sender);
            Span<byte> nonce = stackalloc byte[NonceLength];
            RandomNumberGenerator.Fill(nonce);
            byte[] messageId = new byte[MessageIdLength];
            RandomNumberGenerator.Fill(messageId);
            return EncryptWithRandomness(content, channelId, keyring, sender, nonce, messageId);
        }

        /// <summary>
        /// Reads the readable header of a channel message without a key: epoch, sender and message id. Returns false for
        /// a malformed wire and never throws on input.
        /// </summary>
        /// <param name="wire">The channel message bytes.</param>
        /// <param name="header">The parsed header, or null.</param>
        /// <returns>True when the wire is structurally valid.</returns>
        public static bool TryReadHeader(ReadOnlySpan<byte> wire, out ChannelHeader? header)
        {
            header = null;
            ParsedMessage? parsed = Parse(wire);
            if (parsed == null)
            {
                return false;
            }

            header = new ChannelHeader(parsed.Epoch, parsed.SenderUserId, parsed.SenderDeviceId, parsed.MessageId);
            return true;
        }

        /// <summary>
        /// Encrypts with a caller chosen nonce and message id, so a vector can reproduce the bytes.
        /// </summary>
        internal static byte[] EncryptWithRandomness(ReadOnlySpan<byte> content, string channelId, ChannelKeyring keyring, SenderIdentity sender, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> messageId)
        {
            if (nonce.Length != NonceLength)
            {
                throw new ArgumentException("A channel nonce must be 12 bytes.", nameof(nonce));
            }

            if (messageId.Length != MessageIdLength)
            {
                throw new ArgumentException("A channel message id must be 16 bytes.", nameof(messageId));
            }

            if (content.Length > MaximumContentLength)
            {
                throw new ArgumentOutOfRangeException(nameof(content), "Channel content is too long.");
            }

            string? senderDeviceId = sender.DeviceId;
            if (senderDeviceId == null || !IdentityText.IsValidDeviceId(senderDeviceId))
            {
                throw new ArgumentException("A channel sender needs a device id of 1 to 128 printable ASCII bytes.", nameof(sender));
            }

            byte[] channelBytes = VoiceKeys.EncodeChannelId(channelId);
            byte[] userBytes = EncodeUserId(sender.UserId);
            byte[] deviceBytes = Encoding.ASCII.GetBytes(senderDeviceId);
            uint epoch = keyring.LatestEpoch;
            if (epoch == 0)
            {
                throw new InvalidOperationException("The channel keyring holds no key.");
            }

            byte[] key = SecretBuffer.Allocate(KeyLength);
            if (!keyring.TryGetKey(epoch, key))
            {
                CryptographicOperations.ZeroMemory(key);
                throw new InvalidOperationException("The channel keyring has no key for its newest epoch.");
            }

            int headerLength = 1 + 4 + NonceLength + 1 + userBytes.Length + 1 + deviceBytes.Length + MessageIdLength + 4;
            int ciphertextOffset = headerLength;
            int signatureOffset = ciphertextOffset + content.Length + TagLength;
            byte[] wire = GC.AllocateUninitializedArray<byte>(signatureOffset + SignatureLength, pinned: true);
            bool sealedOk = false;
            try
            {
                wire[0] = Format;
                BinaryPrimitives.WriteUInt32BigEndian(wire.AsSpan(1, 4), epoch);
                nonce.CopyTo(wire.AsSpan(5, NonceLength));
                int offset = 5 + NonceLength;
                wire[offset] = (byte)userBytes.Length;
                offset++;
                userBytes.CopyTo(wire, offset);
                offset += userBytes.Length;
                wire[offset] = (byte)deviceBytes.Length;
                offset++;
                deviceBytes.CopyTo(wire, offset);
                offset += deviceBytes.Length;
                messageId.CopyTo(wire.AsSpan(offset, MessageIdLength));
                offset += MessageIdLength;
                BinaryPrimitives.WriteUInt32BigEndian(wire.AsSpan(offset, 4), (uint)content.Length);

                byte[] aad = BuildAad(channelBytes, wire.AsSpan(0, ciphertextOffset));
                try
                {
                    AesGcm256.Seal(key, nonce, content, aad, wire.AsSpan(ciphertextOffset, content.Length + TagLength));
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(aad);
                }

                byte[] signatureMessage = BuildSignatureMessage(channelBytes, wire.AsSpan(0, signatureOffset));
                try
                {
                    sender.Identity.Sign(signatureMessage, wire.AsSpan(signatureOffset, SignatureLength));
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(signatureMessage);
                }

                sealedOk = true;
                return wire;
            }
            finally
            {
                if (!sealedOk)
                {
                    CryptographicOperations.ZeroMemory(wire);
                }

                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(channelBytes);
                CryptographicOperations.ZeroMemory(userBytes);
                CryptographicOperations.ZeroMemory(deviceBytes);
            }
        }

        private static byte[] BuildAad(ReadOnlySpan<byte> channelBytes, ReadOnlySpan<byte> prefix)
        {
            byte[] aad = new byte[AadLabel.Length + 1 + 1 + channelBytes.Length + prefix.Length];
            AadLabel.CopyTo(aad, 0);
            int offset = AadLabel.Length;
            aad[offset] = 0;
            offset++;
            aad[offset] = (byte)channelBytes.Length;
            offset++;
            channelBytes.CopyTo(aad.AsSpan(offset));
            offset += channelBytes.Length;
            prefix.CopyTo(aad.AsSpan(offset));
            return aad;
        }

        private static byte[] BuildSignatureMessage(ReadOnlySpan<byte> channelBytes, ReadOnlySpan<byte> prefix)
        {
            byte[] message = new byte[SignatureLabel.Length + 1 + 1 + channelBytes.Length + prefix.Length];
            SignatureLabel.CopyTo(message, 0);
            int offset = SignatureLabel.Length;
            message[offset] = 0;
            offset++;
            message[offset] = (byte)channelBytes.Length;
            offset++;
            channelBytes.CopyTo(message.AsSpan(offset));
            offset += channelBytes.Length;
            prefix.CopyTo(message.AsSpan(offset));
            return message;
        }

        private static byte[] EncodeUserId(string? userId)
        {
            if (userId == null)
            {
                throw new ArgumentNullException(nameof(userId));
            }

            int byteCount = Encoding.UTF8.GetByteCount(userId);
            if (byteCount < 1 || byteCount > 255)
            {
                throw new ArgumentException("A sender user id must be 1 to 255 UTF-8 bytes.", nameof(userId));
            }

            return Encoding.UTF8.GetBytes(userId);
        }

        private static ParsedMessage? Parse(ReadOnlySpan<byte> wire)
        {
            if (wire.Length < 1 + 4 + NonceLength)
            {
                return null;
            }

            byte format = wire[0];
            uint epoch = BinaryPrimitives.ReadUInt32BigEndian(wire.Slice(1, 4));
            if (epoch < 1 || epoch > ChannelKeyring.MaxEpoch)
            {
                return null;
            }

            ReadOnlySpan<byte> nonce = wire.Slice(5, NonceLength);
            int offset = 5 + NonceLength;
            string? senderUserId = ReadUserId(wire, ref offset);
            if (senderUserId == null)
            {
                return null;
            }
            string? senderDeviceId = ReadDeviceId(wire, ref offset);
            if (senderDeviceId == null)
            {
                return null;
            }
            if (wire.Length - offset < MessageIdLength + 4)
            {
                return null;
            }

            byte[] messageId = wire.Slice(offset, MessageIdLength).ToArray();
            offset += MessageIdLength;
            uint ciphertextLength = BinaryPrimitives.ReadUInt32BigEndian(wire.Slice(offset, 4));
            offset += 4;
            int ciphertextOffset = offset;
            if (ciphertextLength > int.MaxValue - TagLength || wire.Length - offset < (long)ciphertextLength + TagLength + SignatureLength)
            {
                return null;
            }

            int signatureOffset = offset + (int)ciphertextLength + TagLength;
            if (wire.Length != signatureOffset + SignatureLength)
            {
                return null;
            }

            return new ParsedMessage
            {
                WireFormat = format,
                Epoch = epoch,
                Nonce = nonce.ToArray(),
                SenderUserId = senderUserId,
                SenderDeviceId = senderDeviceId,
                MessageId = messageId,
                PrefixBeforeCiphertext = wire.Slice(0, ciphertextOffset).ToArray(),
                CiphertextLength = (int)ciphertextLength,
                CiphertextAndTag = wire.Slice(ciphertextOffset, (int)ciphertextLength + TagLength).ToArray(),
                PrefixBeforeSignature = wire.Slice(0, signatureOffset).ToArray(),
                Signature = wire.Slice(signatureOffset, SignatureLength).ToArray()
            };
        }

        private static string? ReadDeviceId(ReadOnlySpan<byte> wire, ref int offset)
        {
            if (wire.Length - offset < 1)
            {
                return null;
            }

            int deviceIdLength = wire[offset];
            offset++;
            if (deviceIdLength < 1 || deviceIdLength > IdentityText.MaximumDeviceIdLength || wire.Length - offset < deviceIdLength)
            {
                return null;
            }

            for (int index = 0; index < deviceIdLength; index++)
            {
                byte character = wire[offset + index];
                if (character < 0x21 || character > 0x7e)
                {
                    return null;
                }
            }

            string senderDeviceId = Encoding.ASCII.GetString(wire.Slice(offset, deviceIdLength));
            offset += deviceIdLength;
            return senderDeviceId;
        }

        private static string? ReadUserId(ReadOnlySpan<byte> wire, ref int offset)
        {
            if (wire.Length - offset < 1)
            {
                return null;
            }

            int userIdLength = wire[offset];
            offset++;
            if (userIdLength < 1 || userIdLength > 255 || wire.Length - offset < userIdLength)
            {
                return null;
            }

            ReadOnlySpan<byte> senderUserIdBytes = wire.Slice(offset, userIdLength);
            if (!Utf8.IsValid(senderUserIdBytes))
            {
                return null;
            }

            string senderUserId = Encoding.UTF8.GetString(senderUserIdBytes);

            offset += userIdLength;
            return senderUserId;
        }

        private sealed class ParsedMessage
        {
            internal required byte[] CiphertextAndTag { get; init; }

            internal required int CiphertextLength { get; init; }

            internal required uint Epoch { get; init; }

            internal required byte[] MessageId { get; init; }

            internal required byte[] Nonce { get; init; }

            internal required byte[] PrefixBeforeCiphertext { get; init; }

            internal required byte[] PrefixBeforeSignature { get; init; }

            internal required string SenderDeviceId { get; init; }

            internal required string SenderUserId { get; init; }

            internal required byte[] Signature { get; init; }

            internal required byte WireFormat { get; init; }
        }
    }
}
