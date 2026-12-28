// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The ChaCha20 stream cipher from RFC 8439 section 2.3 with a 96 bit nonce and a 32 bit block counter.
    /// Only the stream is exposed here; confidentiality comes from <see cref="ChaChaPolyAead"/>, which pairs this
    /// keystream with a Poly1305 tag.
    /// </summary>
    public static class ChaCha20
    {
        /// <summary>Keystream block length in bytes.</summary>
        public const int ChaCha20BlockSize = 64;

        /// <summary>Key length in bytes.</summary>
        public const int ChaCha20KeySize = 32;

        /// <summary>Nonce length in bytes (RFC 8439 section 2.3 uses a 96 bit nonce).</summary>
        public const int ChaCha20NonceSize = 12;

        private const uint Constant0 = 0x61707865;
        private const uint Constant1 = 0x3320646e;
        private const uint Constant2 = 0x79622d32;
        private const uint Constant3 = 0x6b206574;

        /// <summary>Exclusive-ors the ChaCha20 keystream over <paramref name="input"/>.</summary>
        /// <param name="key">32 byte key.</param>
        /// <param name="counter">Counter of the first block.</param>
        /// <param name="nonce">12 byte nonce.</param>
        /// <param name="input">Bytes to transform.</param>
        /// <param name="output">Receives the transformed bytes; may be the same buffer as the input.</param>
        /// <exception cref="ArgumentException">A length is wrong.</exception>
        public static void ApplyKeystream(ReadOnlySpan<byte> key, uint counter, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> input, Span<byte> output)
        {
            if (output.Length < input.Length)
            {
                throw new ArgumentException("The output must hold at least as many bytes as the input.", nameof(output));
            }

            Span<byte> block = stackalloc byte[ChaCha20BlockSize];
            int offset = 0;
            uint blockCounter = counter;
            while (offset < input.Length)
            {
                TransformBlock(key, blockCounter, nonce, block);
                int take = Math.Min(ChaCha20BlockSize, input.Length - offset);
                for (int i = 0; i < take; i++)
                {
                    output[offset + i] = (byte)(input[offset + i] ^ block[i]);
                }

                offset += take;
                blockCounter++;
            }

            CryptoBytes.Zero(block);
        }

        /// <summary>Transforms a byte string with the ChaCha20 keystream and returns a new array.</summary>
        /// <param name="key">32 byte key.</param>
        /// <param name="counter">Counter of the first block.</param>
        /// <param name="nonce">12 byte nonce.</param>
        /// <param name="input">Bytes to transform.</param>
        /// <returns>The transformed bytes.</returns>
        public static byte[] ApplyKeystream(ReadOnlySpan<byte> key, uint counter, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> input)
        {
            byte[] output = new byte[input.Length];
            ApplyKeystream(key, counter, nonce, input, output);
            return output;
        }

        /// <summary>Computes one 64 byte keystream block.</summary>
        /// <param name="key">32 byte key.</param>
        /// <param name="counter">Block counter for this block.</param>
        /// <param name="nonce">12 byte nonce.</param>
        /// <param name="destination">Receives exactly one block; must hold at least 64 bytes.</param>
        /// <exception cref="ArgumentException">A length is wrong.</exception>
        public static void TransformBlock(ReadOnlySpan<byte> key, uint counter, ReadOnlySpan<byte> nonce, Span<byte> destination)
        {
            if (key.Length != ChaCha20KeySize)
            {
                throw new ArgumentException("The ChaCha20 key must be 32 bytes.", nameof(key));
            }

            if (nonce.Length != ChaCha20NonceSize)
            {
                throw new ArgumentException("The ChaCha20 nonce must be 12 bytes.", nameof(nonce));
            }

            if (destination.Length < ChaCha20BlockSize)
            {
                throw new ArgumentException("The destination must hold at least 64 bytes.", nameof(destination));
            }

            Span<uint> state = stackalloc uint[16];
            Span<uint> working = stackalloc uint[16];
            state[0] = Constant0;
            state[1] = Constant1;
            state[2] = Constant2;
            state[3] = Constant3;
            for (int i = 0; i < 8; i++)
            {
                state[4 + i] = BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(i * 4));
            }

            state[12] = counter;
            for (int i = 0; i < 3; i++)
            {
                state[13 + i] = BinaryPrimitives.ReadUInt32LittleEndian(nonce.Slice(i * 4));
            }

            state.CopyTo(working);
            for (int round = 0; round < 10; round++)
            {
                QuarterRound(ref working[0], ref working[4], ref working[8], ref working[12]);
                QuarterRound(ref working[1], ref working[5], ref working[9], ref working[13]);
                QuarterRound(ref working[2], ref working[6], ref working[10], ref working[14]);
                QuarterRound(ref working[3], ref working[7], ref working[11], ref working[15]);
                QuarterRound(ref working[0], ref working[5], ref working[10], ref working[15]);
                QuarterRound(ref working[1], ref working[6], ref working[11], ref working[12]);
                QuarterRound(ref working[2], ref working[7], ref working[8], ref working[13]);
                QuarterRound(ref working[3], ref working[4], ref working[9], ref working[14]);
            }

            for (int i = 0; i < 16; i++)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(i * 4), working[i] + state[i]);
            }
        }

        private static void QuarterRound(ref uint a, ref uint b, ref uint c, ref uint d)
        {
            a += b;
            d ^= a;
            d = System.Numerics.BitOperations.RotateLeft(d, 16);
            c += d;
            b ^= c;
            b = System.Numerics.BitOperations.RotateLeft(b, 12);
            a += b;
            d ^= a;
            d = System.Numerics.BitOperations.RotateLeft(d, 8);
            c += d;
            b ^= c;
            b = System.Numerics.BitOperations.RotateLeft(b, 7);
        }
    }
}
