// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The public half of a device link request: the new device id, its X25519 public key, the link nonce and the
    /// expiry. An existing device needs only this to seal a grant for the new device.
    /// </summary>
    public sealed class LinkRequestPublic
    {
        internal LinkRequestPublic(string deviceId, byte[] publicKey, byte[] linkNonce, long expiresAtUnixSeconds)
        {
            DeviceId = deviceId;
            PublicKey = publicKey;
            LinkNonce = linkNonce;
            ExpiresAtUnixSeconds = expiresAtUnixSeconds;
        }

        /// <summary>Gets the new device identifier.</summary>
        public string DeviceId { get; }

        /// <summary>Gets the 32 byte X25519 public key of the new device.</summary>
        public byte[] PublicKey { get; }

        /// <summary>Gets the 16 byte link nonce.</summary>
        public byte[] LinkNonce { get; }

        /// <summary>Gets the expiry time in Unix seconds.</summary>
        public long ExpiresAtUnixSeconds { get; }

        internal ReadOnlySpan<byte> PublicKeySpan
        {
            get { return PublicKey; }
        }

        internal ReadOnlySpan<byte> LinkNonceSpan
        {
            get { return LinkNonce; }
        }
    }
}
