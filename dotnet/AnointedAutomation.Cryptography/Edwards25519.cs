// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// A point on the twisted Edwards curve edwards25519 in extended coordinates (X : Y : Z : T), where x = X / Z,
    /// y = Y / Z and x * y = T / Z.
    /// </summary>
    internal struct EdwardsPoint
    {
        internal FieldElement T;
        internal FieldElement X;
        internal FieldElement Y;
        internal FieldElement Z;
    }

    /// <summary>
    /// Point arithmetic on edwards25519 with the complete formulas for a = -1 from RFC 8032 section 5.1.4. Addition,
    /// doubling and selection are branch free; decoding and the small order test run only on public values.
    /// </summary>
    internal static class Edwards25519
    {
        private static readonly FieldElement D = DecodeField(Encodings.DEncoding);
        private static readonly FieldElement D2 = DecodeField(Encodings.D2Encoding);
        private static readonly EdwardsPoint IdentityPoint = CreateIdentity();
        private static readonly FieldElement SqrtMinusOne = DecodeField(Encodings.SqrtMinusOneEncoding);
        // Decoding depends on the initialized field constants above.
        private static readonly EdwardsPoint ValidatedBasePoint = DecodeBasePoint();

        /// <summary>
        /// Adds two curve points with the complete twisted Edwards addition formulas.
        /// </summary>
        /// <param name="r">The sum.</param>
        /// <param name="p">The first point.</param>
        /// <param name="q">The second point.</param>
        [SecretDependent]
        internal static void Add(out EdwardsPoint r, in EdwardsPoint p, in EdwardsPoint q)
        {
            Field25519.Sub(out FieldElement y1MinusX1, p.Y, p.X);
            Field25519.Sub(out FieldElement y2MinusX2, q.Y, q.X);
            Field25519.Mul(out FieldElement differenceProduct, y1MinusX1, y2MinusX2);
            Field25519.Add(out FieldElement y1PlusX1, p.Y, p.X);
            Field25519.Add(out FieldElement y2PlusX2, q.Y, q.X);
            Field25519.Mul(out FieldElement sumProduct, y1PlusX1, y2PlusX2);
            Field25519.Mul(out FieldElement t, p.T, q.T);
            Field25519.Mul(out FieldElement c, t, D2);
            Field25519.Mul(out FieldElement d, p.Z, q.Z);
            Field25519.Add(out FieldElement dd, d, d);
            Field25519.Sub(out FieldElement e, sumProduct, differenceProduct);
            Field25519.Sub(out FieldElement f, dd, c);
            Field25519.Add(out FieldElement g, dd, c);
            Field25519.Add(out FieldElement h, sumProduct, differenceProduct);

            r = default;
            Field25519.Mul(out r.X, e, f);
            Field25519.Mul(out r.Y, g, h);
            Field25519.Mul(out r.T, e, h);
            Field25519.Mul(out r.Z, f, g);
        }

        /// <summary>
        /// Doubles a curve point with the dedicated doubling formulas.
        /// </summary>
        /// <param name="r">The doubled point.</param>
        /// <param name="p">The point to double.</param>
        [SecretDependent]
        internal static void Double(out EdwardsPoint r, in EdwardsPoint p)
        {
            Field25519.Square(out FieldElement a, p.X);
            Field25519.Square(out FieldElement b, p.Y);
            Field25519.Square(out FieldElement c, p.Z);
            Field25519.Add(out c, c, c);
            Field25519.Negate(out FieldElement d, a);
            Field25519.Add(out FieldElement xPlusY, p.X, p.Y);
            Field25519.Square(out FieldElement e, xPlusY);
            Field25519.Sub(out e, e, a);
            Field25519.Sub(out e, e, b);
            Field25519.Add(out FieldElement g, d, b);
            Field25519.Sub(out FieldElement f, g, c);
            Field25519.Sub(out FieldElement h, d, b);

            r = default;
            Field25519.Mul(out r.X, e, f);
            Field25519.Mul(out r.Y, g, h);
            Field25519.Mul(out r.T, e, h);
            Field25519.Mul(out r.Z, f, g);
        }

        /// <summary>
        /// Encodes a point as 32 bytes: the y coordinate in little-endian order with the least significant bit of x in
        /// the top bit.
        /// </summary>
        /// <param name="p">The point to encode.</param>
        /// <param name="encoded">The destination, 32 bytes long.</param>
        internal static void Encode(in EdwardsPoint p, Span<byte> encoded)
        {
            Field25519.Invert(out FieldElement zInverse, p.Z);
            Field25519.Mul(out FieldElement x, p.X, zInverse);
            Field25519.Mul(out FieldElement y, p.Y, zInverse);
            Field25519.ToBytes(in y, encoded);
            Span<byte> xBytes = stackalloc byte[Field25519.Length];
            Field25519.ToBytes(in x, xBytes);
            encoded[31] = (byte)(encoded[31] | ((xBytes[0] & 1) << 7));
        }

        /// <summary>
        /// Tells whether a point is the neutral element (0 : 1 : 1 : 0).
        /// </summary>
        /// <param name="p">The point to test.</param>
        /// <returns>True when the point is the identity.</returns>
        internal static bool IsIdentity(in EdwardsPoint p)
        {
            Field25519.Zero(out FieldElement zero);
            return Field25519.Equal(in p.X, in zero) && Field25519.Equal(in p.Y, in p.Z);
        }

        /// <summary>
        /// Tells whether a point has small order, meaning multiplying it by eight gives the identity.
        /// </summary>
        /// <param name="p">The point to test.</param>
        /// <returns>True when the point is in the small order subgroup.</returns>
        internal static bool IsSmallOrder(in EdwardsPoint p)
        {
            Double(out EdwardsPoint doubled, p);
            Double(out doubled, doubled);
            Double(out doubled, doubled);
            return IsIdentity(in doubled);
        }

        /// <summary>
        /// Multiplies an arbitrary point by a scalar with a fixed 255 step double-and-add loop.
        /// </summary>
        /// <param name="scalar">The 32 byte little-endian scalar.</param>
        /// <param name="point">The point to multiply.</param>
        /// <param name="r">The resulting point.</param>
        [SecretDependent]
        internal static void Multiply(ReadOnlySpan<byte> scalar, in EdwardsPoint point, out EdwardsPoint r)
        {
            EdwardsPoint accumulator = IdentityPoint;
            for (int bit = 254; bit >= 0; bit--)
            {
                Double(out EdwardsPoint doubled, accumulator);
                ulong choose = (ulong)((scalar[bit >> 3] >> (bit & 7)) & 1);
                Select(out EdwardsPoint addend, point, IdentityPoint, choose);
                Add(out EdwardsPoint sum, doubled, addend);
                accumulator = sum;
            }

            r = accumulator;
        }

        /// <summary>
        /// Multiplies the base point by a scalar with a fixed 255 step double-and-add loop.
        /// </summary>
        /// <param name="scalar">The 32 byte little-endian scalar.</param>
        /// <param name="r">The resulting point.</param>
        [SecretDependent]
        internal static void MultiplyBase(ReadOnlySpan<byte> scalar, out EdwardsPoint r)
        {
            Multiply(scalar, ValidatedBasePoint, out r);
        }

        /// <summary>
        /// Selects one of two points without branching.
        /// </summary>
        /// <param name="r">The selected point.</param>
        /// <param name="first">The point chosen by a one bit.</param>
        /// <param name="second">The point chosen by a zero bit.</param>
        /// <param name="chooseFirst">One or zero.</param>
        [SecretDependent]
        internal static void Select(out EdwardsPoint r, in EdwardsPoint first, in EdwardsPoint second, ulong chooseFirst)
        {
            r = default;
            Field25519.Select(out r.X, first.X, second.X, chooseFirst);
            Field25519.Select(out r.Y, first.Y, second.Y, chooseFirst);
            Field25519.Select(out r.Z, first.Z, second.Z, chooseFirst);
            Field25519.Select(out r.T, first.T, second.T, chooseFirst);
        }

        /// <summary>
        /// Decodes 32 bytes into a curve point, rejecting non-canonical encodings and values with no square root.
        /// </summary>
        /// <param name="encoded">The 32 byte encoding.</param>
        /// <param name="point">The decoded point, or the default point on failure.</param>
        /// <returns>True when the encoding is a canonical curve point.</returns>
        internal static bool TryDecode(ReadOnlySpan<byte> encoded, out EdwardsPoint point)
        {
            point = default;
            if (encoded.Length != Field25519.Length || !Field25519.IsCanonical(encoded))
            {
                return false;
            }

            ulong sign = (ulong)(encoded[31] >> 7);
            Span<byte> yBytes = stackalloc byte[Field25519.Length];
            encoded.CopyTo(yBytes);
            yBytes[31] = (byte)(yBytes[31] & 0x7f);
            Field25519.FromBytes(out FieldElement y, yBytes);
            Field25519.Square(out FieldElement ySquared, y);
            Field25519.One(out FieldElement one);
            Field25519.Sub(out FieldElement u, ySquared, one);
            Field25519.Mul(out FieldElement dySquared, D, ySquared);
            Field25519.Add(out FieldElement v, dySquared, one);
            Field25519.Invert(out FieldElement vInverse, v);
            Field25519.Mul(out FieldElement ratio, u, vInverse);
            Field25519.PowSqrtExponent(out FieldElement x, ratio);
            Field25519.Square(out FieldElement xSquared, x);
            Field25519.Mul(out FieldElement check, v, xSquared);
            if (!Field25519.Equal(in check, in u))
            {
                Field25519.Mul(out x, x, SqrtMinusOne);
                Field25519.Square(out xSquared, x);
                Field25519.Mul(out check, v, xSquared);
                if (!Field25519.Equal(in check, in u))
                {
                    return false;
                }
            }

            Field25519.Zero(out FieldElement zero);
            if (Field25519.Equal(in x, in zero) && sign == 1)
            {
                return false;
            }

            Span<byte> xBytes = stackalloc byte[Field25519.Length];
            Field25519.ToBytes(in x, xBytes);
            if ((ulong)(xBytes[0] & 1) != sign)
            {
                Field25519.Negate(out x, x);
            }

            point = default;
            point.X = x;
            point.Y = y;
            Field25519.One(out point.Z);
            Field25519.Mul(out point.T, x, y);
            return true;
        }

        private static EdwardsPoint CreateIdentity()
        {
            Field25519.Zero(out FieldElement zero);
            Field25519.One(out FieldElement one);
            EdwardsPoint identity = default;
            identity.X = zero;
            identity.Y = one;
            identity.Z = one;
            identity.T = zero;
            return identity;
        }

        private static EdwardsPoint DecodeBasePoint()
        {
            if (!TryDecode(Encodings.BasePointEncoding, out EdwardsPoint decoded))
            {
                throw new InvalidOperationException("The edwards25519 base point encoding did not decode.");
            }

            return decoded;
        }

        private static FieldElement DecodeField(byte[] encoding)
        {
            Field25519.FromBytes(out FieldElement value, encoding);
            return value;
        }

        private static class Encodings
        {
            internal static readonly byte[] BasePointEncoding =
            {
                0x58, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66,
                0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66, 0x66,
            };

            internal static readonly byte[] D2Encoding =
            {
                0x59, 0xf1, 0xb2, 0x26, 0x94, 0x9b, 0xd6, 0xeb, 0x56, 0xb1, 0x83, 0x82, 0x9a, 0x14, 0xe0, 0x00,
                0x30, 0xd1, 0xf3, 0xee, 0xf2, 0x80, 0x8e, 0x19, 0xe7, 0xfc, 0xdf, 0x56, 0xdc, 0xd9, 0x06, 0x24,
            };
            internal static readonly byte[] DEncoding =
            {
                0xa3, 0x78, 0x59, 0x13, 0xca, 0x4d, 0xeb, 0x75, 0xab, 0xd8, 0x41, 0x41, 0x4d, 0x0a, 0x70, 0x00,
                0x98, 0xe8, 0x79, 0x77, 0x79, 0x40, 0xc7, 0x8c, 0x73, 0xfe, 0x6f, 0x2b, 0xee, 0x6c, 0x03, 0x52,
            };
            internal static readonly byte[] SqrtMinusOneEncoding =
            {
                0xb0, 0xa0, 0x0e, 0x4a, 0x27, 0x1b, 0xee, 0xc4, 0x78, 0xe4, 0x2f, 0xad, 0x06, 0x18, 0x43, 0x2f,
                0xa7, 0xd7, 0xfb, 0x3d, 0x99, 0x00, 0x4d, 0x2b, 0x0b, 0xdf, 0xc1, 0x4f, 0x80, 0x24, 0x83, 0x2b,
            };
        }
    }
}
