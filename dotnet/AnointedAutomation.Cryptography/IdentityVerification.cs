// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Safety numbers and contact codes for checking identities out of band, designed in this library with SHA-512,
    /// SHA-256, base32 (RFC 4648 section 6) and constant time comparison.
    /// </summary>
    public static class IdentityVerification
    {
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        /// <summary>
        /// The number of characters in a contact code.
        /// </summary>
        public const int ContactCodeLength = 40;

        private const int IdentityKeyLength = 32;

        /// <summary>
        /// The largest number of device identity keys a contact code covers.
        /// </summary>
        public const int MaxContactCodeKeys = 16;

        /// <summary>
        /// The smallest number of device identity keys a contact code covers.
        /// </summary>
        public const int MinContactCodeKeys = 1;

        /// <summary>
        /// The number of five digit groups in a safety number.
        /// </summary>
        public const int SafetyNumberGroups = 12;

        /// <summary>
        /// The number of hash rounds used for each half of a safety number.
        /// </summary>
        public const int SafetyNumberIterations = 2000;

        private static readonly byte[] ContactCodeLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.ContactCode");
        private static readonly byte[] SafetyNumberLabel = Encoding.UTF8.GetBytes("AnointedAutomation.Cryptography.SafetyNumber");

        /// <summary>
        /// Checks a contact code a user typed: spaces, dashes and lower case letters are accepted; one changed
        /// character is rejected. The comparison is constant time.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="deviceIdentityKeys">The device identity public keys.</param>
        /// <param name="entered">The code the user typed.</param>
        /// <returns>True when the code matches.</returns>
        public static bool CheckContactCode(string userId, IReadOnlyList<byte[]> deviceIdentityKeys, string entered)
        {
            if (entered == null)
            {
                return false;
            }

            string expected = ContactCode(userId, deviceIdentityKeys);
            byte[] expectedBytes = Encoding.ASCII.GetBytes(expected);
            byte[] enteredBytes = Encoding.ASCII.GetBytes(NormalizeContactCode(entered));
            if (expectedBytes.Length != enteredBytes.Length)
            {
                CryptographicOperations.ZeroMemory(enteredBytes);
                return false;
            }

            bool match = CryptographicOperations.FixedTimeEquals(expectedBytes, enteredBytes);
            CryptographicOperations.ZeroMemory(enteredBytes);
            return match;
        }

        /// <summary>
        /// Builds the 40 character contact code of a user's device identity keys. Keys are sorted and duplicates
        /// removed first, so the order the caller supplies them in does not matter.
        /// </summary>
        /// <param name="userId">The user identifier, 1 to 255 UTF-8 bytes.</param>
        /// <param name="deviceIdentityKeys">One to sixteen 32 byte device identity public keys.</param>
        /// <returns>The contact code, in the RFC 4648 section 6 alphabet.</returns>
        /// <exception cref="ArgumentNullException">The key list or one of its entries is null.</exception>
        /// <exception cref="ArgumentException">The identifier is invalid, a key is not 32 bytes, or the key count is outside 1 to 16.</exception>
        public static string ContactCode(string userId, IReadOnlyList<byte[]> deviceIdentityKeys)
        {
            if (deviceIdentityKeys == null)
            {
                throw new ArgumentNullException(nameof(deviceIdentityKeys));
            }

            byte[] user = EncodeUserId(userId);
            List<byte[]> keys = new List<byte[]>(deviceIdentityKeys.Count);
            try
            {
                for (int index = 0; index < deviceIdentityKeys.Count; index++)
                {
                    byte[]? key = deviceIdentityKeys[index];
                    if (key == null)
                    {
                        throw new ArgumentNullException(nameof(deviceIdentityKeys), "A device identity key cannot be null.");
                    }

                    if (key.Length != IdentityKeyLength)
                    {
                        throw new ArgumentException("A device identity key must be 32 bytes.", nameof(deviceIdentityKeys));
                    }

                    keys.Add(key);
                }

                if (keys.Count < MinContactCodeKeys || keys.Count > MaxContactCodeKeys)
                {
                    throw new ArgumentException("A contact code covers 1 to 16 device identity keys.", nameof(deviceIdentityKeys));
                }

                keys.Sort(CompareKeys);
                byte[] digest = SecretBuffer.Allocate(32);
                try
                {
                    using (IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                    {
                        Span<byte> separator = stackalloc byte[1];
                        Span<byte> length = stackalloc byte[1];
                        length[0] = (byte)user.Length;
                        hasher.AppendData(ContactCodeLabel);
                        hasher.AppendData(separator);
                        hasher.AppendData(length);
                        hasher.AppendData(user);
                        byte[]? previous = null;
                        for (int index = 0; index < keys.Count; index++)
                        {
                            if (previous != null && CryptographicOperations.FixedTimeEquals(previous, keys[index]))
                            {
                                continue;
                            }

                            hasher.AppendData(keys[index]);
                            previous = keys[index];
                        }

                        hasher.GetHashAndReset(digest);
                    }

                    return ToBase32(digest.AsSpan(0, 25));
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(digest);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(user);
            }
        }

        /// <summary>
        /// Groups a contact code into eight groups of five characters separated by dashes.
        /// </summary>
        /// <param name="code">The 40 character contact code.</param>
        /// <returns>The formatted code.</returns>
        /// <exception cref="ArgumentNullException">The code is null.</exception>
        public static string FormatContactCode(string code)
        {
            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            string normalized = NormalizeContactCode(code);
            StringBuilder text = new StringBuilder(47);
            for (int group = 0; group < 8; group++)
            {
                if (group > 0)
                {
                    text.Append('-');
                }

                int start = group * 5;
                int length = Math.Min(5, normalized.Length - start);
                if (length <= 0)
                {
                    break;
                }

                text.Append(normalized, start, length);
            }

            return text.ToString();
        }

        /// <summary>
        /// Normalizes a contact code typed by a user: spaces and dashes are removed and letters are upper cased.
        /// </summary>
        /// <param name="code">The code as typed.</param>
        /// <returns>The normalized code.</returns>
        /// <exception cref="ArgumentNullException">The code is null.</exception>
        public static string NormalizeContactCode(string code)
        {
            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            StringBuilder text = new StringBuilder(code.Length);
            for (int index = 0; index < code.Length; index++)
            {
                char character = code[index];
                if (character == ' ' || character == '-')
                {
                    continue;
                }

                text.Append(char.ToUpperInvariant(character));
            }

            return text.ToString();
        }

        /// <summary>
        /// Builds the 71 character safety number of two identities: twelve five digit groups separated by spaces.
        /// The result is symmetric, so both parties see the same number.
        /// </summary>
        /// <param name="identityKeyA">The 32 byte identity public key of the first party.</param>
        /// <param name="userIdA">The user identifier of the first party, 1 to 255 UTF-8 bytes.</param>
        /// <param name="identityKeyB">The 32 byte identity public key of the second party.</param>
        /// <param name="userIdB">The user identifier of the second party, 1 to 255 UTF-8 bytes.</param>
        /// <returns>The safety number.</returns>
        /// <exception cref="ArgumentException">A key is not 32 bytes, an identifier is invalid, or the keys are equal.</exception>
        public static string SafetyNumber(ReadOnlySpan<byte> identityKeyA, string userIdA, ReadOnlySpan<byte> identityKeyB, string userIdB)
        {
            if (identityKeyA.Length != IdentityKeyLength || identityKeyB.Length != IdentityKeyLength)
            {
                throw new ArgumentException("An identity public key must be 32 bytes.");
            }

            if (CryptographicOperations.FixedTimeEquals(identityKeyA, identityKeyB))
            {
                throw new ArgumentException("A safety number needs two different identity keys.");
            }

            byte[] userA = EncodeUserId(userIdA);
            byte[] userB = EncodeUserId(userIdB);
            byte[] halfA = SecretBuffer.Allocate(64);
            byte[] halfB = SecretBuffer.Allocate(64);
            byte[] digest = SecretBuffer.Allocate(64);
            try
            {
                ComputeSafetyHalf(identityKeyA, userA, halfA);
                ComputeSafetyHalf(identityKeyB, userB, halfB);
                bool aFirst = identityKeyA.SequenceCompareTo(identityKeyB) < 0;
                using (IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA512))
                {
                    hasher.AppendData(aFirst ? halfA : halfB);
                    hasher.AppendData(aFirst ? halfB : halfA);
                    hasher.GetHashAndReset(digest);
                }

                StringBuilder text = new StringBuilder(71);
                for (int group = 0; group < SafetyNumberGroups; group++)
                {
                    if (group > 0)
                    {
                        text.Append(' ');
                    }

                    uint value = BinaryPrimitives.ReadUInt32BigEndian(digest.AsSpan(group * 4, 4));
                    int digits = (int)(value % 100000);
                    text.Append(digits.ToString("D5", System.Globalization.CultureInfo.InvariantCulture));
                }

                return text.ToString();
            }
            finally
            {
                CryptographicOperations.ZeroMemory(halfA);
                CryptographicOperations.ZeroMemory(halfB);
                CryptographicOperations.ZeroMemory(digest);
                CryptographicOperations.ZeroMemory(userA);
                CryptographicOperations.ZeroMemory(userB);
            }
        }

        private static int CompareKeys(byte[] left, byte[] right)
        {
            return left.AsSpan().SequenceCompareTo(right);
        }

        private static void ComputeSafetyHalf(ReadOnlySpan<byte> identityKey, ReadOnlySpan<byte> userId, Span<byte> half)
        {
            using (IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA512))
            {
                Span<byte> separator = stackalloc byte[1];
                Span<byte> length = stackalloc byte[1];
                length[0] = (byte)userId.Length;
                hasher.AppendData(SafetyNumberLabel);
                hasher.AppendData(separator);
                hasher.AppendData(identityKey);
                hasher.AppendData(length);
                hasher.AppendData(userId);
                hasher.GetHashAndReset(half);
            }

            byte[] previous = SecretBuffer.Allocate(64);
            try
            {
                half.CopyTo(previous);
                for (int round = 1; round < SafetyNumberIterations; round++)
                {
                    using (IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA512))
                    {
                        hasher.AppendData(previous);
                        hasher.AppendData(identityKey);
                        hasher.GetHashAndReset(half);
                    }

                    half.CopyTo(previous);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(previous);
            }
        }

        private static byte[] EncodeUserId(string userId)
        {
            if (userId == null)
            {
                throw new ArgumentNullException(nameof(userId));
            }

            int byteCount = Encoding.UTF8.GetByteCount(userId);
            if (byteCount < 1 || byteCount > 255)
            {
                throw new ArgumentException("A user id must be 1 to 255 UTF-8 bytes.", nameof(userId));
            }

            return Encoding.UTF8.GetBytes(userId);
        }

        private static string ToBase32(ReadOnlySpan<byte> bytes)
        {
            StringBuilder text = new StringBuilder(40);
            int buffer = 0;
            int bits = 0;
            for (int index = 0; index < bytes.Length; index++)
            {
                buffer = (buffer << 8) | bytes[index];
                bits += 8;
                while (bits >= 5)
                {
                    bits -= 5;
                    text.Append(Base32Alphabet[(buffer >> bits) & 31]);
                }
            }

            if (bits > 0)
            {
                text.Append(Base32Alphabet[(buffer << (5 - bits)) & 31]);
            }

            return text.ToString();
        }

    }
}
