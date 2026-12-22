// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// X25519 Diffie-Hellman on Curve25519, written from RFC 7748 section 5: a Montgomery ladder over GF(2^255 - 19)
    /// with a constant-time conditional swap, so the same instruction sequence runs for every private key.
    /// </summary>
    public static class X25519
    {
        /// <summary>
        /// The length, in bytes, of an X25519 private key, public key and shared secret.
        /// </summary>
        public const int KeyLength = Field25519.Length;

        private const int ScalarBits = 255;

        /// <summary>
        /// Creates a fresh private key and its public key from the operating system's random number generator.
        /// </summary>
        /// <param name="privateKey">The destination for the 32 byte private key.</param>
        /// <param name="publicKey">The destination for the 32 byte public key.</param>
        /// <exception cref="ArgumentException">Either span is not 32 bytes long.</exception>
        [SecretDependent]
        public static void GenerateKeyPair(Span<byte> privateKey, Span<byte> publicKey)
        {
            ValidateLength(privateKey, nameof(privateKey));
            ValidateLength(publicKey, nameof(publicKey));
            RandomNumberGenerator.Fill(privateKey);
            PublicKeyCore(privateKey, publicKey);
        }

        /// <summary>
        /// Derives the public key that belongs to a private key, clamping the scalar as RFC 7748 requires.
        /// </summary>
        /// <param name="privateKey">The 32 byte private key.</param>
        /// <param name="publicKey">The destination for the 32 byte public key.</param>
        /// <exception cref="ArgumentException">Either span is not 32 bytes long.</exception>
        [SecretDependent]
        public static void PublicKeyFromPrivate(ReadOnlySpan<byte> privateKey, Span<byte> publicKey)
        {
            ValidateLength(privateKey, nameof(privateKey));
            ValidateLength(publicKey, nameof(publicKey));
            PublicKeyCore(privateKey, publicKey);
        }

        /// <summary>
        /// Computes the shared secret of a private key and a peer's public key.
        /// </summary>
        /// <param name="privateKey">The 32 byte private key.</param>
        /// <param name="peerPublicKey">The peer's 32 byte public key.</param>
        /// <param name="sharedSecret">The destination for the 32 byte shared secret.</param>
        /// <returns>True on success; false when the result is 32 zero bytes, which zeroes the destination.</returns>
        /// <exception cref="ArgumentException">A span is not 32 bytes long.</exception>
        [SecretDependent]
        public static bool TryAgree(ReadOnlySpan<byte> privateKey, ReadOnlySpan<byte> peerPublicKey, Span<byte> sharedSecret)
        {
            ValidateLength(privateKey, nameof(privateKey));
            ValidateLength(peerPublicKey, nameof(peerPublicKey));
            ValidateLength(sharedSecret, nameof(sharedSecret));
            return AgreeCore(privateKey, peerPublicKey, sharedSecret);
        }

        [SecretDependent]
        private static bool AgreeCore(ReadOnlySpan<byte> privateKey, ReadOnlySpan<byte> peerPublicKey, Span<byte> sharedSecret)
        {
            ScalarMultiplyCore(privateKey, peerPublicKey, sharedSecret);

            uint accumulator = 0;
            for (int index = 0; index < KeyLength; index++)
            {
                accumulator |= sharedSecret[index];
            }

            uint nonzero = (accumulator | (0U - accumulator)) >> 31;
            uint mask = 0U - nonzero;
            for (int index = 0; index < KeyLength; index++)
            {
                sharedSecret[index] = (byte)(sharedSecret[index] & (byte)mask);
            }

            return nonzero == 1U;
        }

        private static void PublicKeyCore(ReadOnlySpan<byte> privateKey, Span<byte> publicKey)
        {
            Span<byte> basePoint = stackalloc byte[KeyLength];
            basePoint.Clear();
            basePoint[0] = 9;
            ScalarMultiplyCore(privateKey, basePoint, publicKey);
        }

        [SecretDependent]
        private static void ScalarMultiplyCore(ReadOnlySpan<byte> scalar, ReadOnlySpan<byte> uCoordinate, Span<byte> result)
        {
            Span<byte> clamped = stackalloc byte[KeyLength];
            scalar.CopyTo(clamped);
            clamped[0] = (byte)(clamped[0] & 248);
            clamped[31] = (byte)(clamped[31] & 127);
            clamped[31] = (byte)(clamped[31] | 64);

            Field25519.FromBytes(out FieldElement x1, uCoordinate);

            Field25519.One(out FieldElement x2);
            Field25519.Zero(out FieldElement z2);
            FieldElement x3 = x1;
            Field25519.One(out FieldElement z3);

            ulong swap = 0;
            for (int bit = ScalarBits - 1; bit >= 0; bit--)
            {
                ulong scalarBit = (ulong)(clamped[bit >> 3] >> (bit & 7)) & 1UL;
                swap ^= scalarBit;
                Field25519.ConditionalSwap(ref x2, ref x3, swap);
                Field25519.ConditionalSwap(ref z2, ref z3, swap);
                swap = scalarBit;

                Field25519.Add(out FieldElement a, x2, z2);
                Field25519.Square(out FieldElement aa, a);
                Field25519.Sub(out FieldElement b, x2, z2);
                Field25519.Square(out FieldElement bb, b);
                Field25519.Sub(out FieldElement e, aa, bb);
                Field25519.Add(out FieldElement c, x3, z3);
                Field25519.Sub(out FieldElement d, x3, z3);
                Field25519.Mul(out FieldElement da, d, a);
                Field25519.Mul(out FieldElement cb, c, b);
                Field25519.Add(out FieldElement sum, da, cb);
                Field25519.Square(out x3, sum);
                Field25519.Sub(out FieldElement difference, da, cb);
                Field25519.Square(out FieldElement differenceSquared, difference);
                Field25519.Mul(out z3, x1, differenceSquared);
                Field25519.Mul(out x2, aa, bb);
                Field25519.MulSmall(out FieldElement a24e, e, 121665);
                Field25519.Add(out FieldElement t2, aa, a24e);
                Field25519.Mul(out z2, e, t2);
            }

            Field25519.ConditionalSwap(ref x2, ref x3, swap);
            Field25519.ConditionalSwap(ref z2, ref z3, swap);

            Field25519.Invert(out FieldElement z2Inverse, z2);
            Field25519.Mul(out FieldElement x, x2, z2Inverse);
            Field25519.ToBytes(in x, result);
        }

        private static void ValidateLength(ReadOnlySpan<byte> span, string parameterName)
        {
            if (span.Length != KeyLength)
            {
                throw new ArgumentException("An X25519 value must be " + KeyLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", parameterName);
            }
        }

        private static void ValidateLength(Span<byte> span, string parameterName)
        {
            ValidateLength((ReadOnlySpan<byte>)span, parameterName);
        }
    }
}
