// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// A device link request created on the new device: the X25519 key pair, the link nonce, the device id and the
    /// expiry. <see cref="Dispose"/> zeroes the private key.
    /// </summary>
    public sealed class LinkRequest : IDisposable
    {
        private readonly byte[] _privateKey;
        private bool _disposed;

        internal LinkRequest(string deviceId, byte[] privateKey, byte[] publicKey, byte[] linkNonce, long expiresAtUnixSeconds)
        {
            DeviceId = deviceId;
            _privateKey = privateKey;
            PublicKey = publicKey;
            LinkNonce = linkNonce;
            ExpiresAtUnixSeconds = expiresAtUnixSeconds;
        }

        /// <summary>Gets the new device identifier.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string DeviceId { get; }

        /// <summary>Gets the expiry time in Unix seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long ExpiresAtUnixSeconds { get; }

        /// <summary>Gets the 16 byte link nonce.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public byte[] LinkNonce { get; }

        /// <summary>Gets the 32 byte X25519 public key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public byte[] PublicKey { get; }

        internal ReadOnlySpan<byte> LinkNonceSpan
        {
            get { return LinkNonce; }
        }

        internal ReadOnlySpan<byte> PrivateKeySpan
        {
            get
            {
                ThrowIfDisposed();
                return _privateKey;
            }
        }

        internal ReadOnlySpan<byte> PublicKeySpan
        {
            get { return PublicKey; }
        }

        /// <summary>Zeroes the private key.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            CryptographicOperations.ZeroMemory(_privateKey);
            _disposed = true;
        }

        internal void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(LinkRequest));
            }
        }

        internal LinkRequestPublic ToPublic()
        {
            return new LinkRequestPublic(DeviceId, PublicKey, LinkNonce, ExpiresAtUnixSeconds);
        }
    }
}
