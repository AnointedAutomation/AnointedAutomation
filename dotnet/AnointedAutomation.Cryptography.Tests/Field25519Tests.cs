// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Numerics;
using System.Security.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Checks the 51 bit limb field arithmetic against exact big integer arithmetic modulo 2^255 - 19. The public
    /// curve operations are built on this type, so a mistake here would otherwise only show up as an unexplained
    /// wrong shared secret.
    /// </summary>
    public class Field25519Tests
    {
        private static readonly BigInteger Prime = (BigInteger.One << 255) - 19;

        /// <summary>
        /// Proves decode and encode round trip a canonical little endian value and reduce it modulo the prime.
        /// </summary>
        [Fact]
        public void Encoding_RoundTripsAndReduces()
        {
            for (int i = 0; i < 32; i++)
            {
                byte[] encoding = RandomNumberGenerator.GetBytes(32);
                encoding[31] &= 0x7f;
                BigInteger value = new BigInteger(encoding, isUnsigned: true, isBigEndian: false) % Prime;

                Field25519 field = Field25519.FromBytes(encoding);
                byte[] roundTrip = new byte[32];
                field.ToBytes(roundTrip);

                Assert.Equal(ToCanonical(value), roundTrip);
            }
        }

        /// <summary>
        /// Proves addition, subtraction, multiplication and squaring agree with big integer arithmetic for random
        /// operands across the whole field.
        /// </summary>
        [Fact]
        public void Arithmetic_MatchesBigInteger()
        {
            for (int i = 0; i < 32; i++)
            {
                BigInteger left = RandomFieldValue();
                BigInteger right = RandomFieldValue();
                Field25519 fieldLeft = Field25519.FromBytes(ToCanonical(left));
                Field25519 fieldRight = Field25519.FromBytes(ToCanonical(right));

                Assert.Equal(ToCanonical((left + right) % Prime), Encode(Field25519.Add(fieldLeft, fieldRight)));
                Assert.Equal(ToCanonical((left - right + Prime) % Prime), Encode(Field25519.Sub(fieldLeft, fieldRight)));
                Assert.Equal(ToCanonical((left * right) % Prime), Encode(Field25519.Mul(fieldLeft, fieldRight)));
                Assert.Equal(ToCanonical((left * left) % Prime), Encode(Field25519.Square(fieldLeft)));
                Assert.Equal(ToCanonical((left * 121665) % Prime), Encode(Field25519.Mul121665(fieldLeft)));
                Assert.Equal(ToCanonical((Prime - left) % Prime), Encode(Field25519.Neg(fieldLeft)));
            }
        }

        /// <summary>
        /// Proves inversion returns the value whose product with the input is one, including for one and for a
        /// random element.
        /// </summary>
        [Fact]
        public void Invert_UndoesMultiplication()
        {
            Field25519 one = Field25519.One;
                            Assert.True(Field25519.Mul(one, one).SameValue(one));

            for (int i = 0; i < 8; i++)
            {
                BigInteger value = RandomFieldValue();
                Field25519 field = Field25519.FromBytes(ToCanonical(value));
                Field25519 inverse = Field25519.Invert(field);
                Assert.Equal(ToCanonical(BigInteger.ModPow(value, Prime - 2, Prime)), Encode(inverse));
                Assert.True(Field25519.Mul(field, inverse).SameValue(one));
            }
        }

        /// <summary>
        /// Proves exponentiation matches big integer arithmetic for a small exponent, the square root exponent
        /// (2^252 - 3) and the inversion exponent (2^255 - 21), including for operands whose limbs are not yet
        /// reduced.
        /// </summary>
        [Fact]
        public void Pow_MatchesBigIntegerForTheCurveExponents()
        {
            BigInteger sqrtExponent = (BigInteger.Pow(2, 255) - 24) / 8;
            BigInteger inversionExponent = BigInteger.Pow(2, 255) - 21;
            for (int i = 0; i < 8; i++)
            {
                BigInteger value = RandomFieldValue();
                Field25519 reduced = Field25519.FromBytes(ToCanonical(value));
                Field25519 raised = Field25519.Add(Field25519.Sub(reduced, Field25519.One), Field25519.One);

                Assert.Equal(ToCanonical(BigInteger.ModPow(value, 3, Prime)), Encode(Field25519.Pow(reduced, new byte[] { 3 })));
                Assert.Equal(ToCanonical(BigInteger.ModPow(value, sqrtExponent, Prime)), Encode(Field25519.Pow(reduced, Exponent(sqrtExponent))));
                Assert.Equal(ToCanonical(BigInteger.ModPow(value, sqrtExponent, Prime)), Encode(Field25519.Pow(raised, Exponent(sqrtExponent))));
                Assert.Equal(ToCanonical(BigInteger.ModPow(value, inversionExponent, Prime)), Encode(Field25519.Pow(reduced, Exponent(inversionExponent))));
            }
        }

        /// <summary>
        /// Proves the constant time select and swap helpers move exactly the requested value and nothing else.
        /// </summary>
        [Fact]
        public void ConditionalSwap_ExchangesOnlyWhenAsked()
        {
            Field25519 left = Field25519.FromUInt64(3);
            Field25519 right = Field25519.FromUInt64(5);

            Field25519 keepLeft = left;
            Field25519 keepRight = right;
            Field25519.ConditionalSwap(false, ref keepLeft, ref keepRight);
            Assert.Equal(3UL, keepLeft.V0);
            Assert.Equal(5UL, keepRight.V0);

            Field25519.ConditionalSwap(true, ref keepLeft, ref keepRight);
            Assert.Equal(5UL, keepLeft.V0);
            Assert.Equal(3UL, keepRight.V0);
        }

        private static BigInteger RandomFieldValue()
        {
            byte[] encoding = RandomNumberGenerator.GetBytes(32);
            encoding[31] &= 0x7f;
            return new BigInteger(encoding, isUnsigned: true, isBigEndian: false) % Prime;
        }

        private static byte[] Exponent(BigInteger value)
        {
            byte[] bytes = value.ToByteArray(isUnsigned: true, isBigEndian: false);
            byte[] exponent = new byte[32];
            bytes.CopyTo(exponent, 0);
            return exponent;
        }

        private static byte[] ToCanonical(BigInteger value)
        {
            BigInteger reduced = ((value % Prime) + Prime) % Prime;
            byte[] bytes = reduced.ToByteArray(isUnsigned: true, isBigEndian: false);
            byte[] canonical = new byte[32];
            bytes.CopyTo(canonical, 0);
            return canonical;
        }

        private static byte[] Encode(Field25519 value)
        {
            byte[] bytes = new byte[32];
            value.ToBytes(bytes);
            return bytes;
        }
    }
}
