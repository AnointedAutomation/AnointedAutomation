// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Derives the key that encrypts one voice channel in one epoch from the group channel key.
    /// </summary>
    public static class VoiceKeys
    {
        /// <summary>
        /// The length, in bytes, of a derived voice channel key.
        /// </summary>
        public const int KeyLength = CryptographyInfo.KeyLength;

        private static readonly byte[] Label = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.VoiceKey");

        /// <summary>
        /// Derives a voice channel key:
        /// <c>HKDF-SHA256(ikm = channelKey, salt = empty, info = "AnointedAutomation.Cryptography.VoiceKey" || 0x00 || u8 channelIdLength || channelId || u32 epoch, 32)</c>.
        /// The channel id is used exactly as given, with no case folding.
        /// </summary>
        /// <param name="channelKey">The 32 byte group channel key.</param>
        /// <param name="channelId">The channel identifier, 1 to 255 UTF-8 bytes.</param>
        /// <param name="epoch">The keyring epoch, 1 or greater.</param>
        /// <param name="output">The destination for the 32 byte voice channel key.</param>
        /// <exception cref="ArgumentOutOfRangeException">The epoch is zero.</exception>
        /// <exception cref="ArgumentException">The channel key is not 32 bytes, the channel id is invalid, or the destination is not 32 bytes.</exception>
        public static void DeriveVoiceChannelKey(ReadOnlySpan<byte> channelKey, string channelId, uint epoch, Span<byte> output)
        {
            if (channelKey.Length != KeyLength)
            {
                throw new ArgumentException("A channel key must be 32 bytes.", nameof(channelKey));
            }

            if (output.Length != KeyLength)
            {
                throw new ArgumentException("A voice channel key must be 32 bytes.", nameof(output));
            }

            if (epoch == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(epoch), "An epoch starts at 1.");
            }

            byte[] channelIdBytes = EncodeChannelId(channelId);
            byte[] info = new byte[Label.Length + 1 + 1 + channelIdBytes.Length + 4];
            try
            {
                Label.CopyTo(info, 0);
                info[Label.Length] = 0;
                info[Label.Length + 1] = (byte)channelIdBytes.Length;
                channelIdBytes.CopyTo(info, Label.Length + 2);
                BinaryPrimitives.WriteUInt32BigEndian(info.AsSpan(Label.Length + 2 + channelIdBytes.Length, 4), epoch);
                Hkdf.DeriveSha256(channelKey, ReadOnlySpan<byte>.Empty, info, output);
            }
            finally
            {
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(channelIdBytes);
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(info);
            }
        }

        internal static byte[] EncodeChannelId(string channelId)
        {
            if (channelId == null)
            {
                throw new ArgumentNullException(nameof(channelId));
            }

            int byteCount = Encoding.UTF8.GetByteCount(channelId);
            if (byteCount < 1 || byteCount > 255)
            {
                throw new ArgumentException("A channel id must be 1 to 255 UTF-8 bytes.", nameof(channelId));
            }

            return Encoding.UTF8.GetBytes(channelId);
        }
    }
}
