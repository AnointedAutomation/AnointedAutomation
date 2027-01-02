// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// A one-time X25519 prekey: its identifier, public key and private key, which <see cref="Dispose"/> zeroes.
    /// </summary>
    public sealed class OneTimePrekey : IDisposable
    {
        private readonly byte[] privateKey;
        private readonly byte[] publicKey;
        private bool disposed;

        private OneTimePrekey(uint id, byte[] privateKey, byte[] publicKey)
        {
            Id = id;
            this.privateKey = privateKey;
            this.publicKey = publicKey;
        }

        /// <summary>
        /// Gets the prekey identifier.
        /// </summary>
        public uint Id { get; }

        /// <summary>
        /// Gets the 32 byte X25519 public key.
        /// </summary>
        public ReadOnlySpan<byte> PublicKey
        {
            get
            {
                return publicKey;
            }
        }

        /// <summary>
        /// Creates a one-time prekey with a fresh random X25519 private key.
        /// </summary>
        /// <param name="id">The prekey identifier.</param>
        /// <returns>The one-time prekey.</returns>
        public static OneTimePrekey Create(uint id)
        {
            byte[] privateKey = GC.AllocateUninitializedArray<byte>(X25519.KeyLength, pinned: true);
            byte[] publicKey = new byte[X25519.KeyLength];
            bool created = false;
            try
            {
                RandomNumberGenerator.Fill(privateKey);
                X25519.PublicKeyFromPrivate(privateKey, publicKey);
                OneTimePrekey prekey = new OneTimePrekey(id, privateKey, publicKey);
                created = true;
                return prekey;
            }
            finally
            {
                if (!created)
                {
                    CryptographicOperations.ZeroMemory(privateKey);
                }
            }
        }

        /// <summary>
        /// Zeroes the private key.
        /// </summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            CryptographicOperations.ZeroMemory(privateKey);
            disposed = true;
        }
    }
}
