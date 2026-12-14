// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The franking pieces a relay uses without ever seeing a message: a sender commits to the message with a key only it
    /// holds, the relay stamps the commitment with the message metadata, and a report reveals the key and message so the
    /// stamp and commitment can be checked.
    /// </summary>
    public static class MessageFranking
    {
        /// <summary>
        /// The length, in bytes, of a franking key, commitment and server stamp.
        /// </summary>
        public const int Length = 32;

        /// <summary>
        /// The length, in bytes, of a franked message identifier.
        /// </summary>
        public const int MessageIdLength = 16;

        private static readonly byte[] CommitmentLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.Franking.Commitment");
        private static readonly byte[] StampLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.Franking.Stamp");

        /// <summary>
        /// Seals a message with a fresh random franking key. The returned content is the key followed by the message and
        /// is what the sender encrypts; the returned commitment is sent to the relay beside the envelope.
        /// </summary>
        /// <param name="message">The message bytes.</param>
        /// <returns>The content to encrypt and the commitment the relay stores.</returns>
        public static FrankedContent Seal(ReadOnlySpan<byte> message)
        {
            byte[] frankingKey = GC.AllocateUninitializedArray<byte>(Length, pinned: true);
            try
            {
                RandomNumberGenerator.Fill(frankingKey);
                return SealWithKey(frankingKey, message);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(frankingKey);
            }
        }

        /// <summary>
        /// Seals a message with a caller-supplied key, so the format can be reproduced from a fixed vector.
        /// </summary>
        /// <param name="frankingKey">The 32 byte sender franking key.</param>
        /// <param name="message">The message bytes.</param>
        /// <returns>The content to encrypt and the commitment the relay stores.</returns>
        /// <exception cref="ArgumentException">The key is not 32 bytes long.</exception>
        internal static FrankedContent SealWithKey(ReadOnlySpan<byte> frankingKey, ReadOnlySpan<byte> message)
        {
            if (frankingKey.Length != Length)
            {
                throw new ArgumentException("A franking key must be " + Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(frankingKey));
            }

            byte[] content = GC.AllocateUninitializedArray<byte>(Length + message.Length, pinned: true);
            frankingKey.CopyTo(content);
            message.CopyTo(content.AsSpan(Length));
            byte[] commitment = ComputeCommitment(frankingKey, message);
            return new FrankedContent(content, commitment);
        }

        /// <summary>
        /// Splits franked content back into the franking key and the message, so a recipient can report exactly the
        /// message it received.
        /// </summary>
        /// <param name="content">The content produced by <see cref="Seal"/>.</param>
        /// <param name="frankingKey">The 32 byte sender franking key.</param>
        /// <param name="message">The message bytes.</param>
        /// <returns>False when the content is shorter than 32 bytes.</returns>
        public static bool TryOpen(ReadOnlySpan<byte> content, out byte[] frankingKey, out byte[] message)
        {
            if (content.Length < Length)
            {
                frankingKey = Array.Empty<byte>();
                message = Array.Empty<byte>();
                return false;
            }

            frankingKey = GC.AllocateUninitializedArray<byte>(Length, pinned: true);
            content.Slice(0, Length).CopyTo(frankingKey);
            message = GC.AllocateUninitializedArray<byte>(content.Length - Length, pinned: true);
            content.Slice(Length).CopyTo(message);
            return true;
        }

        /// <summary>
        /// Stamps a commitment and its message metadata with the relay key, so a report cannot be altered or replayed
        /// under another sender, device, message id or time.
        /// </summary>
        /// <param name="serverKey">The 32 byte relay franking key.</param>
        /// <param name="commitment">The 32 byte sender commitment.</param>
        /// <param name="senderUserId">The authenticated sender user identifier.</param>
        /// <param name="senderDeviceId">The authenticated sender device identifier.</param>
        /// <param name="messageId">The 16 byte message identifier.</param>
        /// <param name="serverTimeMs">The relay receive time in Unix milliseconds.</param>
        /// <returns>The 32 byte stamp.</returns>
        /// <exception cref="ArgumentException">A key or the message id has the wrong length or an identifier is invalid.</exception>
        public static byte[] ServerStamp(ReadOnlySpan<byte> serverKey, ReadOnlySpan<byte> commitment, string senderUserId, string senderDeviceId, ReadOnlySpan<byte> messageId, long serverTimeMs)
        {
            if (serverKey.Length != Length)
            {
                throw new ArgumentException("A franking server key must be " + Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(serverKey));
            }

            if (commitment.Length != Length || messageId.Length != MessageIdLength)
            {
                throw new ArgumentException("A commitment is 32 bytes and a message id is 16 bytes.");
            }

            byte[] message = BuildStampMessage(commitment, senderUserId, senderDeviceId, messageId, serverTimeMs);
            try
            {
                return HMACSHA256.HashData(serverKey, message);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(message);
            }
        }

        /// <summary>
        /// Checks a report: the franking key must reproduce the commitment and the server stamp must match the report
        /// metadata. Never throws on malformed input.
        /// </summary>
        /// <param name="serverKey">The 32 byte relay franking key.</param>
        /// <param name="commitment">The commitment the relay stored.</param>
        /// <param name="stamp">The stamp the relay issued.</param>
        /// <param name="senderUserId">The sender user identifier.</param>
        /// <param name="senderDeviceId">The sender device identifier.</param>
        /// <param name="messageId">The 16 byte message identifier.</param>
        /// <param name="serverTimeMs">The stored relay receive time in Unix milliseconds.</param>
        /// <param name="frankingKey">The key the reporter reveals.</param>
        /// <param name="message">The message the reporter reveals.</param>
        /// <returns>True only when both the commitment and the stamp verify.</returns>
        public static bool VerifyReport(ReadOnlySpan<byte> serverKey, ReadOnlySpan<byte> commitment, ReadOnlySpan<byte> stamp, string senderUserId, string senderDeviceId, ReadOnlySpan<byte> messageId, long serverTimeMs, ReadOnlySpan<byte> frankingKey, ReadOnlySpan<byte> message)
        {
            if (serverKey.Length != Length || commitment.Length != Length || stamp.Length != Length || messageId.Length != MessageIdLength || frankingKey.Length != Length)
            {
                return false;
            }

            if (senderUserId == null || senderDeviceId == null || IdentityText.IsValidDeviceId(senderDeviceId) == false)
            {
                return false;
            }

            Span<byte> userBuffer = stackalloc byte[255];
            if (IdentityText.TryEncode(senderUserId, 1, 255, userBuffer, out _) == false)
            {
                return false;
            }

            byte[] expectedCommitment = ComputeCommitment(frankingKey, message);
            if (CryptographicOperations.FixedTimeEquals(expectedCommitment, commitment) == false)
            {
                CryptographicOperations.ZeroMemory(expectedCommitment);
                return false;
            }

            CryptographicOperations.ZeroMemory(expectedCommitment);
            byte[] expectedStamp = BuildStampMessage(commitment, senderUserId, senderDeviceId, messageId, serverTimeMs);
            try
            {
                byte[] computed = HMACSHA256.HashData(serverKey, expectedStamp);
                bool valid = CryptographicOperations.FixedTimeEquals(computed, stamp);
                CryptographicOperations.ZeroMemory(computed);
                return valid;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(expectedStamp);
            }
        }

        private static byte[] ComputeCommitment(ReadOnlySpan<byte> frankingKey, ReadOnlySpan<byte> message)
        {
            byte[] input = GC.AllocateUninitializedArray<byte>(CommitmentLabel.Length + 1 + message.Length, pinned: true);
            try
            {
                CommitmentLabel.CopyTo(input, 0);
                input[CommitmentLabel.Length] = 0;
                message.CopyTo(input.AsSpan(CommitmentLabel.Length + 1));
                return HMACSHA256.HashData(frankingKey, input);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(input);
            }
        }

        private static byte[] BuildStampMessage(ReadOnlySpan<byte> commitment, string senderUserId, string senderDeviceId, ReadOnlySpan<byte> messageId, long serverTimeMs)
        {
            if (IdentityText.IsValidDeviceId(senderDeviceId) == false)
            {
                throw new ArgumentException("A sender device identifier must be 1 to 128 printable ASCII bytes.", nameof(senderDeviceId));
            }

            Span<byte> userBuffer = stackalloc byte[255];
            if (IdentityText.TryEncode(senderUserId, 1, 255, userBuffer, out int userLength) == false)
            {
                throw new ArgumentException("A sender user identifier must be 1 to 255 UTF-8 bytes.", nameof(senderUserId));
            }

            byte[] userBytes = userBuffer.Slice(0, userLength).ToArray();
            byte[] deviceBytes = Encoding.ASCII.GetBytes(senderDeviceId);
            byte[] message = GC.AllocateUninitializedArray<byte>(StampLabel.Length + 1 + Length + 1 + userBytes.Length + 1 + deviceBytes.Length + MessageIdLength + 8, pinned: true);
            bool built = false;
            try
            {
                StampLabel.CopyTo(message, 0);
                int offset = StampLabel.Length;
                message[offset] = 0;
                offset++;
                commitment.CopyTo(message.AsSpan(offset));
                offset += Length;
                message[offset] = (byte)userBytes.Length;
                offset++;
                userBytes.CopyTo(message, offset);
                offset += userBytes.Length;
                message[offset] = (byte)deviceBytes.Length;
                offset++;
                deviceBytes.CopyTo(message, offset);
                offset += deviceBytes.Length;
                messageId.CopyTo(message.AsSpan(offset));
                offset += MessageIdLength;
                BinaryPrimitives.WriteInt64BigEndian(message.AsSpan(offset), serverTimeMs);
                built = true;
                return message;
            }
            finally
            {
                if (built == false)
                {
                    CryptographicOperations.ZeroMemory(message);
                }

                CryptographicOperations.ZeroMemory(userBytes);
                CryptographicOperations.ZeroMemory(deviceBytes);
            }
        }
    }
}
