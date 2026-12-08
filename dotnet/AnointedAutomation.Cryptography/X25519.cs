// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// X25519 from RFC 7748: the Diffie-Hellman function on Curve25519 in Montgomery form, written from the RFC's
    /// ladder and clamping rules. Anointed Chat uses it to agree short lived keys for device linking and call setup,
    /// never as a long term identity.
    /// </summary>
    public static class X25519
    {
        /// <summary>Length of a private key, public key and shared secret, in bytes.</summary>
        public const int KeySize = 32;

        private static readonly byte[] BasePoint = { 9, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        /// <summary>Creates a fresh private key from the operating system random source.</summary>
        /// <returns>32 random bytes; clamping happens when the key is used.</returns>
        public static byte[] GeneratePrivateKey()
        {
            return RandomNumberGenerator.GetBytes(KeySize);
        }

        /// <summary>Derives the public key that matches a private key.</summary>
        /// <param name="privateKey">32 byte private key.</param>
        /// <returns>The 32 byte public key.</returns>
        /// <exception cref="ArgumentException">The private key is not 32 bytes.</exception>
        public static byte[] GetPublicKey(ReadOnlySpan<byte> privateKey)
        {
            return ScalarMultiply(privateKey, BasePoint);
        }

        /// <summary>Computes the X25519 shared secret.</summary>
        /// <param name="privateKey">Our 32 byte private key.</param>
        /// <param name="publicKey">The peer's 32 byte public key.</param>
        /// <returns>The 32 byte shared secret.</returns>
        /// <exception cref="ArgumentException">A key is not 32 bytes.</exception>
        /// <exception cref="CryptographicException">The secret is all zeros, the peer sent a low order point.</exception>
        public static byte[] SharedSecret(ReadOnlySpan<byte> privateKey, ReadOnlySpan<byte> publicKey)
        {
            byte[] secret = ScalarMultiply(privateKey, publicKey);
            if (CryptoBytes.IsZero(secret))
            {
                CryptoBytes.Zero(secret);
                throw new CryptographicException("The X25519 shared secret is all zeros; the peer public key is a low order point.");
            }

            return secret;
        }

        /// <summary>Tries to compute the X25519 shared secret without throwing.</summary>
        /// <param name="privateKey">Our 32 byte private key.</param>
        /// <param name="publicKey">The peer's 32 byte public key.</param>
        /// <param name="sharedSecret">Receives the secret on success, otherwise an empty array.</param>
        /// <returns>True when a non-zero secret was produced.</returns>
        public static bool TrySharedSecret(ReadOnlySpan<byte> privateKey, ReadOnlySpan<byte> publicKey, out byte[] sharedSecret)
        {
            if (privateKey.Length != KeySize || publicKey.Length != KeySize)
            {
                sharedSecret = Array.Empty<byte>();
                return false;
            }

            byte[] secret = ScalarMultiply(privateKey, publicKey);
            if (CryptoBytes.IsZero(secret))
            {
                CryptoBytes.Zero(secret);
                sharedSecret = Array.Empty<byte>();
                return false;
            }

            sharedSecret = secret;
            return true;
        }

        private static byte[] ScalarMultiply(ReadOnlySpan<byte> privateKey, ReadOnlySpan<byte> publicKey)
        {
            if (privateKey.Length != KeySize)
            {
                throw new ArgumentException("The X25519 private key must be 32 bytes.", nameof(privateKey));
            }

            if (publicKey.Length != KeySize)
            {
                throw new ArgumentException("The X25519 public key must be 32 bytes.", nameof(publicKey));
            }

            Span<byte> scalar = stackalloc byte[KeySize];
            privateKey.CopyTo(scalar);

            // RFC 7748 section 5: clear the three low bits, clear bit 255 and set bit 254.
            scalar[0] &= 248;
            scalar[31] &= 127;
            scalar[31] |= 64;

            Field25519 x1 = Field25519.FromBytes(publicKey);
            Field25519 x2 = Field25519.One;
            Field25519 z2 = Field25519.Zero;
            Field25519 x3 = x1;
            Field25519 z3 = Field25519.One;
            int swap = 0;

            for (int bit = 254; bit >= 0; bit--)
            {
                int current = (scalar[bit >> 3] >> (bit & 7)) & 1;
                swap ^= current;
                Field25519.ConditionalSwap(swap == 1, ref x2, ref x3);
                Field25519.ConditionalSwap(swap == 1, ref z2, ref z3);
                swap = current;

                Field25519 a = Field25519.Add(x2, z2);
                Field25519 aa = Field25519.Square(a);
                Field25519 b = Field25519.Sub(x2, z2);
                Field25519 bb = Field25519.Square(b);
                Field25519 e = Field25519.Sub(aa, bb);
                Field25519 c = Field25519.Add(x3, z3);
                Field25519 d = Field25519.Sub(x3, z3);
                Field25519 da = Field25519.Mul(d, a);
                Field25519 cb = Field25519.Mul(c, b);
                x3 = Field25519.Square(Field25519.Add(da, cb));
                z3 = Field25519.Mul(x1, Field25519.Square(Field25519.Sub(da, cb)));
                x2 = Field25519.Mul(aa, bb);
                z2 = Field25519.Mul(e, Field25519.Add(aa, Field25519.Mul121665(e)));
            }

            Field25519.ConditionalSwap(swap == 1, ref x2, ref x3);
            Field25519.ConditionalSwap(swap == 1, ref z2, ref z3);

            Field25519 result = Field25519.Mul(x2, Field25519.Invert(z2));
            byte[] output = new byte[KeySize];
            result.ToBytes(output);
            CryptoBytes.Zero(scalar);
            return output;
        }
    }
}
