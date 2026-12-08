// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Byte encodings and comparisons shared by every Anointed Chat cryptographic type. Encodings are lowercase hex or
    /// unpadded base64url; comparisons never branch on the compared bytes, so a caller cannot learn a secret from timing.
    /// </summary>
    public static class CryptoBytes
    {
        /// <summary>Writes <paramref name="value"/> as lowercase hexadecimal.</summary>
        /// <param name="value">Bytes to encode.</param>
        /// <returns>The lowercase hex string, empty for empty input.</returns>
        public static string ToHex(ReadOnlySpan<byte> value)
        {
            return Convert.ToHexStringLower(value);
        }

        /// <summary>Reads a hexadecimal string into bytes.</summary>
        /// <param name="hex">Hex text, upper or lower case, even length.</param>
        /// <returns>The decoded bytes.</returns>
        /// <exception cref="FormatException">The text is not valid hexadecimal.</exception>
        public static byte[] FromHex(string hex)
        {
            ArgumentNullException.ThrowIfNull(hex);
            return Convert.FromHexString(hex);
        }

        /// <summary>Writes <paramref name="value"/> as unpadded base64url (RFC 4648 section 5).</summary>
        /// <param name="value">Bytes to encode.</param>
        /// <returns>The base64url string, without '=' padding.</returns>
        public static string ToBase64Url(ReadOnlySpan<byte> value)
        {
            return Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>Reads an unpadded base64url string into bytes.</summary>
        /// <param name="text">Base64url text; padding is optional.</param>
        /// <returns>The decoded bytes.</returns>
        /// <exception cref="FormatException">The text is not valid base64url.</exception>
        public static byte[] FromBase64Url(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            string base64 = text.Replace('-', '+').Replace('_', '/');
            switch (base64.Length % 4)
            {
                case 0:
                    break;
                case 2:
                    base64 += "==";
                    break;
                case 3:
                    base64 += "=";
                    break;
                default:
                    throw new FormatException("The base64url text has an invalid length.");
            }

            return Convert.FromBase64String(base64);
        }

        /// <summary>Compares two byte strings in time independent of their contents.</summary>
        /// <param name="left">First byte string.</param>
        /// <param name="right">Second byte string.</param>
        /// <returns>True when both have the same length and the same bytes.</returns>
        public static bool FixedTimeEquals(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right)
        {
            return CryptographicOperations.FixedTimeEquals(left, right);
        }

        /// <summary>Overwrites key material so it does not linger in memory.</summary>
        /// <param name="buffer">Buffer to clear.</param>
        public static void Zero(Span<byte> buffer)
        {
            CryptographicOperations.ZeroMemory(buffer);
        }

        /// <summary>Reports whether every byte of the buffer is zero.</summary>
        /// <param name="value">Buffer to inspect.</param>
        /// <returns>True for an empty buffer or a buffer of only zero bytes.</returns>
        public static bool IsZero(ReadOnlySpan<byte> value)
        {
            return value.IndexOfAnyExcept((byte)0) < 0;
        }

        /// <summary>Concatenates byte strings into one new array.</summary>
        /// <param name="parts">Parts to concatenate, in order.</param>
        /// <returns>A new array holding the parts back to back.</returns>
        public static byte[] Concat(params ReadOnlyMemory<byte>[] parts)
        {
            ArgumentNullException.ThrowIfNull(parts);
            int length = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                length = checked(length + parts[i].Length);
            }

            byte[] result = new byte[length];
            int offset = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].Span.CopyTo(result.AsSpan(offset));
                offset += parts[i].Length;
            }

            return result;
        }

        /// <summary>Encodes text as UTF-8 bytes for use in a key derivation label or associated data.</summary>
        /// <param name="text">Text to encode.</param>
        /// <returns>The UTF-8 bytes.</returns>
        public static byte[] Utf8(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            return Encoding.UTF8.GetBytes(text);
        }
    }
}
