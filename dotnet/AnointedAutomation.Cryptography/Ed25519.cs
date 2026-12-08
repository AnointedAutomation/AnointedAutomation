// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Numerics;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Ed25519 signatures from RFC 8032 (PureEdDSA, SHA-512), with the curve constants derived at start up instead of
    /// being copied as opaque blobs. Every Anointed Chat identity is an Ed25519 key pair, and every signed object
    /// (prekeys, device link offers) is signed with it.
    /// </summary>
    /// <remarks>
    /// Scalar arithmetic modulo the group order uses <see cref="BigInteger"/> and is therefore not constant time.
    /// Verification handles only public data; signing handles the private scalar. Replacing the scalar arithmetic with
    /// a fixed limb reduction is tracked for the security review gate (#743).
    /// </remarks>
    public static class Ed25519
    {
        /// <summary>Length of a public key, in bytes.</summary>
        public const int PublicKeySize = 32;

        /// <summary>Length of a private seed, in bytes.</summary>
        public const int SeedSize = 32;

        /// <summary>Length of a signature, in bytes.</summary>
        public const int SignatureSize = 64;

        private static readonly BigInteger GroupOrder =
            (BigInteger.One << 252) + BigInteger.Parse("27742317777372353535851937790883648493", System.Globalization.CultureInfo.InvariantCulture);

        private static readonly Field25519 CurveD = ComputeCurveD();
        private static readonly Field25519 CurveD2 = Field25519.Add(CurveD, CurveD);
        private static readonly Field25519 SqrtMinusOne = Field25519.Pow(Field25519.FromUInt64(2), BuildExponent(BigInteger.Pow(2, 253) - 5));
        private static readonly byte[] SquareRootExponent = BuildExponent((BigInteger.Pow(2, 255) - 24) / 8);
        private static readonly Point BasePoint = DecodeBasePoint();

        /// <summary>Creates a fresh private seed from the operating system random source.</summary>
        /// <returns>32 random bytes to be used as the private seed.</returns>
        public static byte[] GenerateSeed()
        {
            return RandomNumberGenerator.GetBytes(SeedSize);
        }

        /// <summary>Derives the public key that matches a private seed.</summary>
        /// <param name="seed">32 byte private seed.</param>
        /// <returns>The 32 byte public key.</returns>
        /// <exception cref="ArgumentException">The seed is not 32 bytes.</exception>
        public static byte[] GetPublicKey(ReadOnlySpan<byte> seed)
        {
            if (seed.Length != SeedSize)
            {
                throw new ArgumentException("The Ed25519 seed must be 32 bytes.", nameof(seed));
            }

            byte[] expanded = SHA512.HashData(seed);
            try
            {
                BigInteger scalar = ExpandScalar(expanded);
                return Point.MultiplyBase(scalar).Encode();
            }
            finally
            {
                CryptoBytes.Zero(expanded);
            }
        }

        /// <summary>Signs a message with a private seed.</summary>
        /// <param name="seed">32 byte private seed.</param>
        /// <param name="message">Message to sign, of any length.</param>
        /// <returns>The 64 byte signature: R followed by S.</returns>
        /// <exception cref="ArgumentException">The seed is not 32 bytes.</exception>
        public static byte[] Sign(ReadOnlySpan<byte> seed, ReadOnlySpan<byte> message)
        {
            if (seed.Length != SeedSize)
            {
                throw new ArgumentException("The Ed25519 seed must be 32 bytes.", nameof(seed));
            }

            byte[] expanded = SHA512.HashData(seed);
            try
            {
                BigInteger privateScalar = ExpandScalar(expanded);
                byte[] prefix = new byte[32];
                expanded.AsSpan(32, 32).CopyTo(prefix);

                byte[] publicKey = Point.MultiplyBase(privateScalar).Encode();
                BigInteger nonce = HashToScalar(prefix, message);
                byte[] commitment = Point.MultiplyBase(nonce).Encode();
                BigInteger challenge = HashToScalar(commitment, publicKey, message);
                BigInteger response = ((nonce + (challenge * privateScalar)) % GroupOrder + GroupOrder) % GroupOrder;

                byte[] signature = new byte[SignatureSize];
                commitment.CopyTo(signature, 0);
                WriteScalar(response, signature.AsSpan(32));
                return signature;
            }
            finally
            {
                CryptoBytes.Zero(expanded);
            }
        }

        /// <summary>Checks a signature without throwing.</summary>
        /// <param name="publicKey">32 byte public key.</param>
        /// <param name="message">Signed message.</param>
        /// <param name="signature">64 byte signature.</param>
        /// <returns>True when the signature is valid.</returns>
        public static bool TryVerify(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message, ReadOnlySpan<byte> signature)
        {
            if (publicKey.Length != PublicKeySize || signature.Length != SignatureSize)
            {
                return false;
            }

            if (!Point.TryDecode(publicKey, out Point publicPoint) || !Point.TryDecode(signature.Slice(0, 32), out Point commitment))
            {
                return false;
            }

            BigInteger response = ReadScalar(signature.Slice(32));
            if (response >= GroupOrder)
            {
                return false;
            }

            // RFC 8032 section 5.1.7 checks S*B = R + k*A, where k commits to R, A and the message.
            BigInteger challenge = HashToScalar(signature.Slice(0, 32), publicKey, message);
            Point left = Point.MultiplyBase(response);
            Point right = Point.Add(commitment, Point.Multiply(publicPoint, challenge));
            return CryptoBytes.FixedTimeEquals(left.Encode(), right.Encode());
        }

        /// <summary>Checks a signature and throws when it is invalid.</summary>
        /// <param name="publicKey">32 byte public key.</param>
        /// <param name="message">Signed message.</param>
        /// <param name="signature">64 byte signature.</param>
        /// <exception cref="CryptographicException">The signature or the public key is invalid.</exception>
        public static void Verify(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message, ReadOnlySpan<byte> signature)
        {
            if (!TryVerify(publicKey, message, signature))
            {
                throw new CryptographicException("The Ed25519 signature is invalid.");
            }
        }

        private static BigInteger ExpandScalar(ReadOnlySpan<byte> expanded)
        {
            Span<byte> clamped = stackalloc byte[32];
            expanded.Slice(0, 32).CopyTo(clamped);
            clamped[0] &= 248;
            clamped[31] &= 127;
            clamped[31] |= 64;
            return ReadScalar(clamped);
        }

        private static BigInteger HashToScalar(ReadOnlySpan<byte> part1, ReadOnlySpan<byte> part2)
        {
            return HashToScalar(part1, part2, ReadOnlySpan<byte>.Empty);
        }

        private static BigInteger HashToScalar(ReadOnlySpan<byte> part1, ReadOnlySpan<byte> part2, ReadOnlySpan<byte> part3)
        {
            using (IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA512))
            {
                hash.AppendData(part1);
                hash.AppendData(part2);
                hash.AppendData(part3);
                byte[] digest = hash.GetHashAndReset();
                BigInteger value = new BigInteger(digest, isUnsigned: true, isBigEndian: false);
                return value % GroupOrder;
            }
        }

        private static BigInteger ReadScalar(ReadOnlySpan<byte> littleEndian)
        {
            return new BigInteger(littleEndian, isUnsigned: true, isBigEndian: false);
        }

        private static void WriteScalar(BigInteger value, Span<byte> destination)
        {
            destination.Clear();
            byte[] bytes = value.ToByteArray(isUnsigned: true, isBigEndian: false);
            bytes.CopyTo(destination);
        }

        private static byte[] BuildExponent(BigInteger value)
        {
            byte[] bytes = value.ToByteArray(isUnsigned: true, isBigEndian: false);
            byte[] exponent = new byte[32];
            bytes.CopyTo(exponent, 0);
            return exponent;
        }

        private static Field25519 ComputeCurveD()
        {
            Field25519 inverse = Field25519.Invert(Field25519.FromUInt64(121666));
            return Field25519.Neg(Field25519.Mul(Field25519.FromUInt64(121665), inverse));
        }

        private static Point DecodeBasePoint()
        {
            byte[] encoding = new byte[32];
            encoding[0] = 0x58;
            for (int i = 1; i < encoding.Length; i++)
            {
                encoding[i] = 0x66;
            }

            if (!Point.TryDecode(encoding, out Point point))
            {
                throw new InvalidOperationException("The Ed25519 base point could not be decoded.");
            }

            return point;
        }

        /// <summary>A point on edwards25519 in extended twisted Edwards coordinates.</summary>
        private struct Point
        {
            /// <summary>X coordinate times Z.</summary>
            public Field25519 X;

            /// <summary>Y coordinate times Z.</summary>
            public Field25519 Y;

            /// <summary>Z coordinate.</summary>
            public Field25519 Z;

            /// <summary>X times Y divided by Z, kept for the addition formula.</summary>
            public Field25519 T;

            /// <summary>The neutral element.</summary>
            public static Point Identity
            {
                get { return new Point { X = Field25519.Zero, Y = Field25519.One, Z = Field25519.One, T = Field25519.Zero }; }
            }

            /// <summary>Adds two points with the complete twisted Edwards formula for a = -1.</summary>
            /// <param name="left">First point.</param>
            /// <param name="right">Second point.</param>
            /// <returns>The sum.</returns>
            public static Point Add(in Point left, in Point right)
            {
                Field25519 a = Field25519.Mul(Field25519.Sub(left.Y, left.X), Field25519.Sub(right.Y, right.X));
                Field25519 b = Field25519.Mul(Field25519.Add(left.Y, left.X), Field25519.Add(right.Y, right.X));
                Field25519 c = Field25519.Mul(Field25519.Mul(left.T, CurveD2), right.T);
                Field25519 d = Field25519.Mul(Field25519.Add(left.Z, left.Z), right.Z);
                Field25519 e = Field25519.Sub(b, a);
                Field25519 f = Field25519.Sub(d, c);
                Field25519 g = Field25519.Add(d, c);
                Field25519 h = Field25519.Add(b, a);
                return new Point
                {
                    X = Field25519.Mul(e, f),
                    Y = Field25519.Mul(g, h),
                    Z = Field25519.Mul(f, g),
                    T = Field25519.Mul(e, h)
                };
            }

            /// <summary>Selects between two points without branching on the condition.</summary>
            /// <param name="condition">True to take <paramref name="whenTrue"/>.</param>
            /// <param name="whenTrue">Point for a true condition.</param>
            /// <param name="whenFalse">Point for a false condition.</param>
            /// <returns>The selected point.</returns>
            public static Point Select(bool condition, in Point whenTrue, in Point whenFalse)
            {
                ulong mask = condition ? ulong.MaxValue : 0UL;
                return new Point
                {
                    X = Field25519.Choose(mask, whenTrue.X, whenFalse.X),
                    Y = Field25519.Choose(mask, whenTrue.Y, whenFalse.Y),
                    Z = Field25519.Choose(mask, whenTrue.Z, whenFalse.Z),
                    T = Field25519.Choose(mask, whenTrue.T, whenFalse.T)
                };
            }

            /// <summary>Multiplies the base point by a scalar in constant time with respect to the scalar bits.</summary>
            /// <param name="scalar">Non-negative scalar.</param>
            /// <returns>The product.</returns>
            public static Point MultiplyBase(BigInteger scalar)
            {
                return Multiply(BasePoint, scalar);
            }

            /// <summary>Multiplies a point by a scalar, doubling and adding on every bit with a constant time select.</summary>
            /// <param name="point">Point to multiply.</param>
            /// <param name="scalar">Non-negative scalar.</param>
            /// <returns>The product.</returns>
            public static Point Multiply(in Point point, BigInteger scalar)
            {
                byte[] scalarBytes = scalar.ToByteArray(isUnsigned: true, isBigEndian: false);
                Point result = Identity;
                for (int bit = 255; bit >= 0; bit--)
                {
                    result = Add(result, result);
                    Point sum = Add(result, point);
                    int index = bit >> 3;
                    bool set = index < scalarBytes.Length && ((scalarBytes[index] >> (bit & 7)) & 1) != 0;
                    result = Select(set, sum, result);
                }

                return result;
            }

            /// <summary>Encodes the point as 32 bytes: little endian y with the low bit of x in the top bit.</summary>
            /// <returns>The compressed point.</returns>
            public byte[] Encode()
            {
                Field25519 zInverse = Field25519.Invert(Z);
                Field25519 x = Field25519.Mul(X, zInverse);
                Field25519 y = Field25519.Mul(Y, zInverse);
                byte[] encoding = new byte[32];
                y.ToBytes(encoding);
                if (x.IsNegative())
                {
                    encoding[31] |= 0x80;
                }

                return encoding;
            }

            /// <summary>Decodes a compressed point, rejecting non canonical encodings and off curve values.</summary>
            /// <param name="encoding">32 byte compressed point.</param>
            /// <param name="point">Receives the decoded point.</param>
            /// <returns>True when the encoding is a valid point.</returns>
            public static bool TryDecode(ReadOnlySpan<byte> encoding, out Point point)
            {
                point = default(Point);
                if (encoding.Length != 32)
                {
                    return false;
                }

                Span<byte> yBytes = stackalloc byte[32];
                encoding.CopyTo(yBytes);
                bool sign = (yBytes[31] & 0x80) != 0;
                yBytes[31] &= 0x7f;

                Field25519 y = Field25519.FromBytes(yBytes);
                Span<byte> canonical = stackalloc byte[32];
                y.ToBytes(canonical);
                if (!CryptoBytes.FixedTimeEquals(canonical, yBytes))
                {
                    return false;
                }

                Field25519 ySquared = Field25519.Square(y);
                Field25519 u = Field25519.Sub(ySquared, Field25519.One);
                Field25519 v = Field25519.Add(Field25519.Mul(ySquared, CurveD), Field25519.One);
                Field25519 v3 = Field25519.Mul(Field25519.Square(v), v);
                Field25519 v7 = Field25519.Mul(Field25519.Square(v3), v);
                Field25519 x = Field25519.Mul(
                    Field25519.Mul(u, v3),
                    Field25519.Pow(Field25519.Mul(u, v7), SquareRootExponent));
                Field25519 vxSquared = Field25519.Mul(Field25519.Square(x), v);
                if (!vxSquared.SameValue(u))
                {
                    if (!vxSquared.SameValue(Field25519.Neg(u)))
                    {
                        return false;
                    }

                    x = Field25519.Mul(x, SqrtMinusOne);
                }

                if (x.IsZero() && sign)
                {
                    return false;
                }

                if (x.IsNegative() != sign)
                {
                    x = Field25519.Neg(x);
                }

                point = new Point
                {
                    X = x,
                    Y = y,
                    Z = Field25519.One,
                    T = Field25519.Mul(x, y)
                };
                return true;
            }
        }
    }
}
