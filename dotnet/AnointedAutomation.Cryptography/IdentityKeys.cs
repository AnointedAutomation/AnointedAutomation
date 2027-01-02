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
    /// The long-term Ed25519 identity of a device: a 32 byte seed and its public key. The seed is zeroed by
    /// <see cref="Dispose"/>.
    /// </summary>
    public sealed class IdentityKeys : IDisposable
    {
        private readonly byte[] publicKey;
        private readonly byte[] seed;
        private bool disposed;

        private IdentityKeys(byte[] seed, byte[] publicKey)
        {
            this.seed = seed;
            this.publicKey = publicKey;
        }

        /// <summary>
        /// Gets the 32 byte Ed25519 public key of this identity.
        /// </summary>
        public ReadOnlySpan<byte> PublicKey
        {
            get
            {
                return publicKey;
            }
        }

        /// <summary>
        /// Zeroes the seed. The public key stays readable.
        /// </summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            CryptographicOperations.ZeroMemory(seed);
            disposed = true;
        }

        /// <summary>
        /// Creates an identity from a seed.
        /// </summary>
        /// <param name="seed">The 32 byte seed.</param>
        /// <returns>The identity.</returns>
        /// <exception cref="ArgumentException">The seed is not 32 bytes long.</exception>
        public static IdentityKeys FromSeed(ReadOnlySpan<byte> seed)
        {
            if (seed.Length != Ed25519.SeedLength)
            {
                throw new ArgumentException("An identity seed must be " + Ed25519.SeedLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(seed));
            }

            byte[] seedCopy = SecretBuffer.Allocate(Ed25519.SeedLength);
            seed.CopyTo(seedCopy);
            byte[] publicKey = new byte[Ed25519.PublicKeyLength];
            Ed25519.PublicKeyFromSeed(seedCopy, publicKey);
            return new IdentityKeys(seedCopy, publicKey);
        }

        /// <summary>
        /// Creates an identity from a fresh random seed.
        /// </summary>
        /// <returns>The new identity.</returns>
        public static IdentityKeys Generate()
        {
            byte[] seed = GC.AllocateUninitializedArray<byte>(Ed25519.SeedLength, pinned: true);
            RandomNumberGenerator.Fill(seed);
            return FromSeed(seed);
        }

        /// <summary>
        /// Signs a message with this identity.
        /// </summary>
        /// <param name="message">The message to sign.</param>
        /// <param name="signature">The destination for the 64 byte signature.</param>
        /// <exception cref="ObjectDisposedException">The identity has been disposed.</exception>
        /// <exception cref="ArgumentException">The signature span is not 64 bytes long.</exception>
        public void Sign(ReadOnlySpan<byte> message, Span<byte> signature)
        {
            ThrowIfDisposed();
            Ed25519.Sign(seed, message, signature);
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(IdentityKeys));
            }
        }
    }
}
