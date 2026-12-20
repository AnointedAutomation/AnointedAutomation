// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Ed25519 signatures from RFC 8032 section 5.1: SHA-512, the twisted Edwards curve edwards25519 and extended
    /// coordinates. Signing is constant time; verification is strict and may be variable time because every input is
    /// public.
    /// </summary>
    public static unsafe class Ed25519
    {
        /// <summary>
        /// The length, in bytes, of the seed that forms a private key.
        /// </summary>
        public const int SeedLength = 32;

        /// <summary>
        /// The length, in bytes, of a public key.
        /// </summary>
        public const int PublicKeyLength = 32;

        /// <summary>
        /// The length, in bytes, of a signature.
        /// </summary>
        public const int SignatureLength = 64;

        private const int HashLength = 64;

        /// <summary>
        /// Derives the public key of a seed.
        /// </summary>
        /// <param name="seed">The 32 byte seed.</param>
        /// <param name="publicKey">The destination for the 32 byte public key.</param>
        /// <exception cref="ArgumentException">A span has the wrong length.</exception>
        [SecretDependent]
        public static void PublicKeyFromSeed(ReadOnlySpan<byte> seed, Span<byte> publicKey)
        {
            ValidateSeed(seed, nameof(seed));
            ValidateLength(publicKey, PublicKeyLength, nameof(publicKey));
            PublicKeyCore(seed, publicKey);
        }

        /// <summary>
        /// Signs a message with the seed.
        /// </summary>
        /// <param name="seed">The 32 byte seed.</param>
        /// <param name="message">The message, of any length.</param>
        /// <param name="signature">The destination for the 64 byte signature.</param>
        /// <exception cref="ArgumentException">A span has the wrong length.</exception>
        [SecretDependent]
        public static void Sign(ReadOnlySpan<byte> seed, ReadOnlySpan<byte> message, Span<byte> signature)
        {
            ValidateSeed(seed, nameof(seed));
            ValidateLength(signature, SignatureLength, nameof(signature));
            SignCore(seed, message, signature);
        }

        /// <summary>
        /// Verifies a signature with the strict rules of RFC 8032 section 5.1.7 plus the cofactorless equation: S below
        /// the group order, canonical encodings, no small order public key or R, and [S]B equal to R + [k]A.
        /// </summary>
        /// <param name="publicKey">The 32 byte public key.</param>
        /// <param name="message">The message, of any length.</param>
        /// <param name="signature">The 64 byte signature.</param>
        /// <returns>True only when the signature is valid; false for any malformed input.</returns>
        public static bool VerifyStrict(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message, ReadOnlySpan<byte> signature)
        {
            if (publicKey.Length != PublicKeyLength || signature.Length != SignatureLength)
            {
                return false;
            }

            ReadOnlySpan<byte> rBytes = signature.Slice(0, 32);
            ReadOnlySpan<byte> sBytes = signature.Slice(32, 32);
            if (Scalar25519.IsBelowGroupOrder(sBytes) == false)
            {
                return false;
            }

            if (Edwards25519.TryDecode(publicKey, out EdwardsPoint publicPoint) == false)
            {
                return false;
            }

            if (Edwards25519.TryDecode(rBytes, out EdwardsPoint rPoint) == false)
            {
                return false;
            }

            if (Edwards25519.IsSmallOrder(in publicPoint) || Edwards25519.IsSmallOrder(in rPoint))
            {
                return false;
            }

            Span<byte> digest = stackalloc byte[HashLength];
            IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
            try
            {
                hasher.AppendData(rBytes);
                hasher.AppendData(publicKey);
                hasher.AppendData(message);
                hasher.GetHashAndReset(digest);
            }
            finally
            {
                hasher.Dispose();
            }

            Span<ulong> k = stackalloc ulong[4];
            Scalar25519.Reduce(digest, k);
            Span<byte> kBytes = stackalloc byte[32];
            Scalar25519.Write(k, kBytes);

            Edwards25519.MultiplyBase(sBytes, out EdwardsPoint left);
            Edwards25519.Multiply(kBytes, publicPoint, out EdwardsPoint kA);
            Edwards25519.Add(out EdwardsPoint right, rPoint, kA);

            Span<byte> leftEncoded = stackalloc byte[32];
            Span<byte> rightEncoded = stackalloc byte[32];
            Edwards25519.Encode(in left, leftEncoded);
            Edwards25519.Encode(in right, rightEncoded);
            CryptographicOperations.ZeroMemory(digest);
            CryptographicOperations.ZeroMemory(kBytes);
            return CryptographicOperations.FixedTimeEquals(leftEncoded, rightEncoded);
        }

        [SecretDependent]
        private static void PublicKeyCore(ReadOnlySpan<byte> seed, Span<byte> publicKey)
        {
            Span<byte> hash = stackalloc byte[HashLength];
            Span<byte> scalar = stackalloc byte[32];
            try
            {
                SHA512.HashData(seed, hash);
                hash.Slice(0, 32).CopyTo(scalar);
                Clamp(scalar);
                Edwards25519.MultiplyBase(scalar, out EdwardsPoint point);
                Edwards25519.Encode(in point, publicKey);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(hash);
                CryptographicOperations.ZeroMemory(scalar);
            }
        }

        [SecretDependent]
        private static void SignCore(ReadOnlySpan<byte> seed, ReadOnlySpan<byte> message, Span<byte> signature)
        {
            Span<byte> hash = stackalloc byte[HashLength];
            Span<byte> scalar = stackalloc byte[32];
            Span<byte> publicKey = stackalloc byte[32];
            Span<byte> rBytes = stackalloc byte[32];
            Span<byte> digest = stackalloc byte[HashLength];
            Span<byte> kBytes = stackalloc byte[32];
            try
            {
                SHA512.HashData(seed, hash);
                hash.Slice(0, 32).CopyTo(scalar);
                Clamp(scalar);
                Edwards25519.MultiplyBase(scalar, out EdwardsPoint publicPoint);
                Edwards25519.Encode(in publicPoint, publicKey);

                ReadOnlySpan<byte> prefix = hash.Slice(32, 32);
                IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
                try
                {
                    hasher.AppendData(prefix);
                    hasher.AppendData(message);
                    hasher.GetHashAndReset(digest);
                }
                finally
                {
                    hasher.Dispose();
                }

                Span<ulong> r = stackalloc ulong[4];
                Scalar25519.Reduce(digest, r);
                Scalar25519.Write(r, rBytes);
                Edwards25519.MultiplyBase(rBytes, out EdwardsPoint rPoint);
                Edwards25519.Encode(in rPoint, signature.Slice(0, 32));

                hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
                try
                {
                    hasher.AppendData(signature.Slice(0, 32));
                    hasher.AppendData(publicKey);
                    hasher.AppendData(message);
                    hasher.GetHashAndReset(digest);
                }
                finally
                {
                    hasher.Dispose();
                }

                Span<ulong> k = stackalloc ulong[4];
                Scalar25519.Reduce(digest, k);
                Span<ulong> s = stackalloc ulong[4];
                Scalar25519.Read(scalar, s);
                Scalar25519.MultiplyAdd(k, s, r, signature.Slice(32, 32));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(hash);
                CryptographicOperations.ZeroMemory(scalar);
                CryptographicOperations.ZeroMemory(digest);
            }
        }

        private static void Clamp(Span<byte> scalar)
        {
            scalar[0] = (byte)(scalar[0] & 248);
            scalar[31] = (byte)(scalar[31] & 127);
            scalar[31] = (byte)(scalar[31] | 64);
        }

        private static void ValidateSeed(ReadOnlySpan<byte> seed, string parameterName)
        {
            if (seed.Length != SeedLength)
            {
                throw new ArgumentException("An Ed25519 seed must be " + SeedLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", parameterName);
            }
        }

        private static void ValidateLength(Span<byte> span, int length, string parameterName)
        {
            if (span.Length != length)
            {
                throw new ArgumentException("The destination must be " + length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", parameterName);
            }
        }
    }
}
