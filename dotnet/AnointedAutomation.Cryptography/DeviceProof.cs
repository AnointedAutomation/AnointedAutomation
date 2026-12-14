// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Signs and verifies the proof a device presents when it registers: its identity signature over its device
    /// identifier and a Unix timestamp, accepted only inside a five minute window.
    /// </summary>
    public static class DeviceProof
    {
        private static readonly byte[] Label = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.DeviceRegistration");

        /// <summary>
        /// Signs a device registration proof.
        /// </summary>
        /// <param name="identity">The identity of the device.</param>
        /// <param name="deviceId">The device identifier, 1 to 128 printable ASCII bytes.</param>
        /// <param name="unixSeconds">The proof timestamp in Unix seconds.</param>
        /// <param name="signature">The destination for the 64 byte signature.</param>
        /// <exception cref="ArgumentNullException">The identity is null.</exception>
        /// <exception cref="ArgumentException">The device identifier is invalid or the signature span is not 64 bytes long.</exception>
        public static void Sign(IdentityKeys identity, string deviceId, long unixSeconds, Span<byte> signature)
        {
            ArgumentNullException.ThrowIfNull(identity);
            if (IdentityText.IsValidDeviceId(deviceId) == false)
            {
                throw new ArgumentException("A device identifier must be 1 to 128 printable ASCII bytes.", nameof(deviceId));
            }

            Span<byte> message = stackalloc byte[Label.Length + 2 + IdentityText.MaximumDeviceIdLength + 8];
            int length = BuildMessage(deviceId, unixSeconds, message);
            identity.Sign(message.Slice(0, length), signature);
        }

        /// <summary>
        /// Verifies a device registration proof: the signature must be valid and the proof timestamp must be within
        /// <see cref="KeyBundles.RegisterProofWindowSeconds"/> seconds of now.
        /// </summary>
        /// <param name="identityPublicKey">The 32 byte identity public key.</param>
        /// <param name="deviceId">The device identifier.</param>
        /// <param name="proofUnixSeconds">The timestamp the device signed.</param>
        /// <param name="signature">The 64 byte signature.</param>
        /// <param name="nowUnixSeconds">The verifier's current time in Unix seconds.</param>
        /// <returns>True only when the signature is valid and the timestamp is inside the window.</returns>
        public static bool Verify(ReadOnlySpan<byte> identityPublicKey, string deviceId, long proofUnixSeconds, ReadOnlySpan<byte> signature, long nowUnixSeconds)
        {
            if (IdentityText.IsValidDeviceId(deviceId) == false)
            {
                return false;
            }

            Int128 difference = (Int128)nowUnixSeconds - proofUnixSeconds;
            if (difference < 0)
            {
                difference = -difference;
            }

            if (difference > KeyBundles.RegisterProofWindowSeconds)
            {
                return false;
            }

            Span<byte> message = stackalloc byte[Label.Length + 2 + IdentityText.MaximumDeviceIdLength + 8];
            int length = BuildMessage(deviceId, proofUnixSeconds, message);
            return Ed25519.VerifyStrict(identityPublicKey, message.Slice(0, length), signature);
        }

        private static int BuildMessage(string deviceId, long unixSeconds, Span<byte> message)
        {
            Label.CopyTo(message);
            int offset = Label.Length;
            message[offset] = 0;
            offset++;
            message[offset] = (byte)deviceId.Length;
            offset++;
            for (int index = 0; index < deviceId.Length; index++)
            {
                message[offset + index] = (byte)deviceId[index];
            }

            offset += deviceId.Length;
            BinaryPrimitives.WriteUInt64BigEndian(message.Slice(offset), (ulong)unixSeconds);
            offset += 8;
            return offset;
        }
    }
}
