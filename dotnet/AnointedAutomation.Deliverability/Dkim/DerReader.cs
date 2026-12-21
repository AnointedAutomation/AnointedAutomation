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
            ArgumentNullException.ThrowIfNull(der);

            int offset = 0;
            if (!TryReadTlv(der, ref offset, der.Length, out byte outerTag, out int outerStart, out int outerEnd))
            {
                return null;
            }
            if (outerTag != 0x30 || offset != der.Length)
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

            return UsesRsa(der, firstStart, firstEnd) ? ReadBitString(der, firstEnd, outerEnd) : null;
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

        private static int? ReadBitString(byte[] der, int firstEnd, int outerEnd)
        {
            if (firstEnd >= outerEnd)
            {
                return null;
            }

            int bitString = firstEnd;
            if (!TryReadTlv(der, ref bitString, outerEnd, out byte bitTag, out int bitStart, out int bitEnd))
            {
                return null;
            }
            if (bitTag != 0x03 || bitEnd - bitStart < 2 || bitString != outerEnd)
            {
                return null;
            }
            if (der[bitStart] != 0)
            {
                return null;
            }

            return ReadKey(der, bitStart, bitEnd);
        }

        private static int? ReadKey(byte[] der, int bitStart, int bitEnd)
        {
            int key = bitStart + 1;
            if (!TryReadTlv(der, ref key, bitEnd, out byte keyTag, out int keyStart, out int keyEnd))
            {
                return null;
            }
            if (keyTag != 0x30 || key != bitEnd)
            {
                return null;
            }

            int rsa = keyStart;
            if (!TryReadTlv(der, ref rsa, keyEnd, out byte modulusTag, out int modulusStart, out int modulusEnd))
            {
                return null;
            }
            if (modulusTag != 0x02)
            {
                return null;
            }
            if (!TryReadTlv(der, ref rsa, keyEnd, out byte exponentTag, out int exponentStart, out int exponentEnd))
            {
                return null;
            }
            if (exponentTag != 0x02 || exponentEnd <= exponentStart || rsa != keyEnd)
            {
                return null;
            }

            return ModulusBits(der, modulusStart, modulusEnd);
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

        private static bool UsesRsa(byte[] der, int firstStart, int firstEnd)
        {
            int algorithm = firstStart;
            if (!TryReadTlv(der, ref algorithm, firstEnd, out byte oidTag, out int oidStart, out int oidEnd))
            {
                return false;
            }
            if (oidTag != 0x06 || !MatchesOid(der, oidStart, oidEnd))
            {
                return false;
            }
            if (algorithm < firstEnd)
            {
                if (!TryReadTlv(der, ref algorithm, firstEnd, out byte nullTag, out int nullStart, out int nullEnd))
                {
                    return false;
                }
                if (nullTag != 0x05 || nullEnd != nullStart || algorithm != firstEnd)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
