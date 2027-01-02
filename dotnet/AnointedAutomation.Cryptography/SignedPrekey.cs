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
    /// A signed X25519 prekey: its identifier, public key, the identity signature over the signed prekey message, and
    /// the private key, which <see cref="Dispose"/> zeroes.
    /// </summary>
    public sealed class SignedPrekey : IDisposable
    {
        private readonly byte[] privateKey;
        private readonly byte[] publicKey;
        private readonly byte[] signature;
        private bool disposed;

        private SignedPrekey(uint id, byte[] privateKey, byte[] publicKey, byte[] signature)
        {
            Id = id;
            this.privateKey = privateKey;
            this.publicKey = publicKey;
            this.signature = signature;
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
        /// Gets the 64 byte identity signature over the signed prekey message.
        /// </summary>
        public ReadOnlySpan<byte> Signature
        {
            get
            {
                return signature;
            }
        }

        /// <summary>
        /// Creates a signed prekey with a fresh random X25519 private key, signed by the identity.
        /// </summary>
        /// <param name="identity">The identity that signs the prekey.</param>
        /// <param name="id">The prekey identifier.</param>
        /// <returns>The signed prekey.</returns>
        /// <exception cref="ArgumentNullException">The identity is null.</exception>
        public static SignedPrekey Create(IdentityKeys identity, uint id)
        {
            ArgumentNullException.ThrowIfNull(identity);
            byte[] privateKey = GC.AllocateUninitializedArray<byte>(X25519.KeyLength, pinned: true);
            byte[] publicKey = new byte[X25519.KeyLength];
            byte[] signature = new byte[Ed25519.SignatureLength];
            bool created = false;
            try
            {
                RandomNumberGenerator.Fill(privateKey);
                X25519.PublicKeyFromPrivate(privateKey, publicKey);
                Span<byte> message = stackalloc byte[SignedPrekeyMessage.Length];
                BuildSignedPrekeyMessage(id, publicKey, message);
                identity.Sign(message, signature);
                SignedPrekey prekey = new SignedPrekey(id, privateKey, publicKey, signature);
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

        /// <summary>
        /// Builds the byte string that a signed prekey signature covers: the label, a zero byte, the big-endian
        /// identifier and the prekey public key.
        /// </summary>
        /// <param name="id">The prekey identifier.</param>
        /// <param name="prekeyPublicKey">The prekey public key.</param>
        /// <param name="message">The destination, <see cref="SignedPrekeyMessage.Length"/> bytes long.</param>
        internal static void BuildSignedPrekeyMessage(uint id, ReadOnlySpan<byte> prekeyPublicKey, Span<byte> message)
        {
            ReadOnlySpan<byte> label = SignedPrekeyMessage.Label;
            label.CopyTo(message);
            message[label.Length] = 0;
            BinaryPrimitives.WriteUInt32BigEndian(message.Slice(label.Length + 1), id);
            prekeyPublicKey.CopyTo(message.Slice(label.Length + 5));
        }
    }
}
