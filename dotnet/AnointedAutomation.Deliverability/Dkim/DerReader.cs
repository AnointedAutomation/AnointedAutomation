// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Deliverability.Dkim
{
    /// <summary>
    /// Reads the RSA modulus length out of a DER key by hand, so the package needs no crypto library. It accepts the
    /// SubjectPublicKeyInfo of RFC 5280 (<c>SEQUENCE { SEQUENCE { OID rsaEncryption, NULL }, BIT STRING }</c>) and the
    /// bare <c>RSAPublicKey</c> (<c>SEQUENCE { INTEGER n, INTEGER e }</c>) that some publishers put in <c>p=</c>. Any
    /// malformed input returns null; it never throws on key bytes.
    /// </summary>
    internal static class DerReader
    {
        private static readonly byte[] RsaEncryptionOid = new byte[]
        {
            0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01
        };

        /// <summary>Reads the bit length of the RSA modulus in a DER public key.</summary>
        /// <param name="der">The DER bytes of the SubjectPublicKeyInfo or the bare RSAPublicKey.</param>
        /// <returns>The modulus bit length, or null when the bytes are not a readable RSA public key.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="der"/> is null.</exception>
        internal static int? ReadRsaModulusBits(byte[] der)
        {
            if (der == null)
            {
                throw new ArgumentNullException(nameof(der));
            }

            if (!TryReadOuterSequence(der, out int outerStart, out int outerEnd))
            {
                return null;
            }

            int cursor = outerStart;
            if (!TryReadTlv(der, ref cursor, outerEnd, out byte firstTag, out int firstStart, out int firstEnd))
            {
                return null;
            }

            if (firstTag == 0x02)
            {
                return ModulusBits(der, firstStart, firstEnd);
            }
            if (firstTag != 0x30)
            {
                return null;
            }
            if (!ValidateAlgorithm(der, firstStart, firstEnd))
            {
                return null;
            }
            if (!TryReadPublicKey(der, firstEnd, outerEnd, out int modulusStart, out int modulusEnd))
            {
                return null;
            }

            return ModulusBits(der, modulusStart, modulusEnd);
        }

        /// <summary>Compares a DER OBJECT IDENTIFIER value with the rsaEncryption OID body.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="start">The first value byte.</param>
        /// <param name="end">The byte after the last value byte.</param>
        /// <returns>True when the OID is 1.2.840.113549.1.1.1.</returns>
        private static bool MatchesOid(byte[] data, int start, int end)
        {
            if (end - start != RsaEncryptionOid.Length)
            {
                return false;
            }
            for (int i = 0; i < RsaEncryptionOid.Length; i++)
            {
                if (data[start + i] != RsaEncryptionOid[i])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Counts the bits of a DER INTEGER value, dropping the sign byte and leading zero bytes.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="start">The first value byte.</param>
        /// <param name="end">The byte after the last value byte.</param>
        /// <returns>The bit length, or null for a zero modulus.</returns>
        private static int? ModulusBits(byte[] data, int start, int end)
        {
            while (start < end && data[start] == 0)
            {
                start++;
            }
            if (start == end)
            {
                return null;
            }

            int bits = (end - start) * 8;
            byte first = data[start];
            while ((first & 0x80) == 0)
            {
                bits--;
                first = (byte)(first << 1);
            }
            return bits;
        }

        /// <summary>Reads a DER BIT STRING that must cover the rest of its parent and contain a whole key.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="offset">The first byte to read.</param>
        /// <param name="end">The byte after the last readable byte.</param>
        /// <param name="start">The first value byte.</param>
        /// <param name="stop">The byte after the last value byte.</param>
        /// <returns>True when a complete BIT STRING with zero unused bits was read.</returns>
        private static bool TryReadBitString(byte[] data, int offset, int end, out int start, out int stop)
        {
            int position = offset;
            if (!TryReadTlv(data, ref position, end, out byte tag, out start, out stop))
            {
                return false;
            }
            return tag == 0x03 && stop - start >= 2 && position == end && data[start] == 0;
        }

        /// <summary>Reads the optional DER NULL that follows rsaEncryption in a SubjectPublicKeyInfo algorithm.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="offset">The read position, moved past the value on success.</param>
        /// <param name="end">The byte after the last readable byte.</param>
        /// <returns>True when a complete empty NULL value was read to the end of the parent.</returns>
        private static bool TryReadNull(byte[] data, ref int offset, int end)
        {
            if (!TryReadTlv(data, ref offset, end, out byte tag, out int start, out int stop))
            {
                return false;
            }
            return tag == 0x05 && stop == start && offset == end;
        }

        /// <summary>Reads and checks the rsaEncryption OBJECT IDENTIFIER of a SubjectPublicKeyInfo.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="offset">The read position, moved past the value on success.</param>
        /// <param name="end">The byte after the last readable byte.</param>
        /// <returns>True when the OID is rsaEncryption.</returns>
        private static bool TryReadOid(byte[] data, ref int offset, int end)
        {
            if (!TryReadTlv(data, ref offset, end, out byte tag, out int start, out int stop))
            {
                return false;
            }
            return tag == 0x06 && MatchesOid(data, start, stop);
        }

        /// <summary>Reads and checks the outer DER SEQUENCE of a public key.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="start">The first value byte.</param>
        /// <param name="end">The byte after the last value byte.</param>
        /// <returns>True when one SEQUENCE covers all of the bytes.</returns>
        private static bool TryReadOuterSequence(byte[] data, out int start, out int end)
        {
            int offset = 0;
            if (!TryReadTlv(data, ref offset, data.Length, out byte tag, out start, out end))
            {
                return false;
            }
            return tag == 0x30 && offset == data.Length;
        }

        /// <summary>Reads the BIT STRING public key and returns the byte window of its RSAPublicKey sequence.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="offset">The first byte to read.</param>
        /// <param name="end">The byte after the last readable byte.</param>
        /// <param name="modulusStart">The first modulus value byte.</param>
        /// <param name="modulusEnd">The byte after the last modulus value byte.</param>
        /// <returns>True when the BIT STRING holds an RSAPublicKey sequence with a readable modulus.</returns>
        private static bool TryReadPublicKey(byte[] data, int offset, int end, out int modulusStart, out int modulusEnd)
        {
            modulusStart = 0;
            modulusEnd = 0;
            if (offset >= end)
            {
                return false;
            }
            if (!TryReadBitString(data, offset, end, out int bitStart, out int bitEnd))
            {
                return false;
            }

            int key = bitStart + 1;
            if (!TryReadTlv(data, ref key, bitEnd, out byte keyTag, out int keyStart, out int keyEnd))
            {
                return false;
            }
            if (keyTag != 0x30 || key != bitEnd)
            {
                return false;
            }
            return TryReadRsaModulus(data, keyStart, keyEnd, out modulusStart, out modulusEnd);
        }

        /// <summary>Reads the modulus and exponent INTEGER values of an RSAPublicKey sequence.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="offset">The first byte to read.</param>
        /// <param name="end">The byte after the last readable byte.</param>
        /// <param name="modulusStart">The first modulus value byte.</param>
        /// <param name="modulusEnd">The byte after the last modulus value byte.</param>
        /// <returns>True when the modulus and non-empty exponent are the complete sequence.</returns>
        private static bool TryReadRsaModulus(byte[] data, int offset, int end, out int modulusStart, out int modulusEnd)
        {
            modulusStart = 0;
            modulusEnd = 0;
            int rsa = offset;
            if (!TryReadTlv(data, ref rsa, end, out byte modulusTag, out modulusStart, out modulusEnd))
            {
                return false;
            }
            if (modulusTag != 0x02)
            {
                return false;
            }
            if (!TryReadTlv(data, ref rsa, end, out byte exponentTag, out int exponentStart, out int exponentEnd))
            {
                return false;
            }
            return exponentTag == 0x02 && exponentEnd > exponentStart && rsa == end;
        }

        /// <summary>Reads one DER tag, length and value window.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="offset">The read position, moved past the value on success.</param>
        /// <param name="end">The byte after the last readable byte.</param>
        /// <param name="tag">The identifier octet.</param>
        /// <param name="start">The first value byte.</param>
        /// <param name="stop">The byte after the last value byte.</param>
        /// <returns>True when a complete, definite-length value was read.</returns>
        private static bool TryReadTlv(byte[] data, ref int offset, int end, out byte tag, out int start, out int stop)
        {
            tag = 0;
            start = 0;
            stop = 0;
            if (offset >= end)
            {
                return false;
            }

            tag = data[offset];
            offset++;
            if (offset >= end)
            {
                return false;
            }

            int lengthByte = data[offset];
            offset++;
            int length;
            if ((lengthByte & 0x80) == 0)
            {
                length = lengthByte;
            }
            else
            {
                int count = lengthByte & 0x7F;
                if (count == 0 || count > 4 || offset + count > end)
                {
                    return false;
                }
                length = 0;
                for (int i = 0; i < count; i++)
                {
                    length = (length << 8) | data[offset];
                    offset++;
                }
                if (length < 0x80)
                {
                    return false;
                }
            }

            if (offset + length > end)
            {
                return false;
            }
            start = offset;
            stop = offset + length;
            offset = stop;
            return true;
        }

        /// <summary>Reads the rsaEncryption OID and its optional NULL tag from an AlgorithmIdentifier.</summary>
        /// <param name="data">The DER bytes.</param>
        /// <param name="start">The first value byte of the AlgorithmIdentifier.</param>
        /// <param name="end">The byte after the last value byte.</param>
        /// <returns>True when the algorithm is rsaEncryption with no other parameters.</returns>
        private static bool ValidateAlgorithm(byte[] data, int start, int end)
        {
            int algorithm = start;
            if (!TryReadOid(data, ref algorithm, end))
            {
                return false;
            }
            if (algorithm == end)
            {
                return true;
            }
            return TryReadNull(data, ref algorithm, end);
        }
    }
}
