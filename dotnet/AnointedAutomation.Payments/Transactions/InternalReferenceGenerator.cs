// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Payments.Transactions
{
    /// <summary>
    /// Generates and validates the internal reference carried by every <see cref="GatewayTransaction"/>: the
    /// <c>gtx_</c> prefix followed by 26 Crockford base32 characters built from 16 random bytes.
    /// </summary>
    public static class InternalReferenceGenerator
    {
        private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        /// <summary>
        /// The reference prefix.
        /// </summary>
        public const string Prefix = "gtx_";

        private const int RandomByteCount = 16;
        private const int ReferenceCharacterCount = 26;
        private const int ReferenceLength = 30;

        /// <summary>
        /// Tells whether a reference has the <c>gtx_</c> prefix, the expected length and only Crockford base32
        /// characters.
        /// </summary>
        /// <param name="reference">The reference to check.</param>
        /// <returns>True when the reference is in the internal reference format.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reference"/> is null.</exception>
        public static bool IsValid(string reference)
        {
            ArgumentNullException.ThrowIfNull(reference);

            if (reference.Length != ReferenceLength)
            {
                return false;
            }

            if (!reference.StartsWith(Prefix, StringComparison.Ordinal))
            {
                return false;
            }

            for (int index = Prefix.Length; index < reference.Length; index++)
            {
                if (Alphabet.IndexOf(reference[index]) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Returns a new, unguessable internal reference in the <c>gtx_</c> format.
        /// </summary>
        /// <returns>A reference of 30 characters: the prefix and 26 Crockford base32 characters.</returns>
        public static string Next()
        {
            byte[] randomBytes = new byte[RandomByteCount];
            RandomNumberGenerator.Fill(randomBytes);

            StringBuilder builder = new StringBuilder(ReferenceLength);
            builder.Append(Prefix);

            for (int characterIndex = 0; characterIndex < ReferenceCharacterCount; characterIndex++)
            {
                int value = 0;
                for (int bitOffset = 0; bitOffset < 5; bitOffset++)
                {
                    int bitPosition = (characterIndex * 5) + bitOffset;
                    int bit = 0;
                    if (bitPosition < RandomByteCount * 8)
                    {
                        bit = (randomBytes[bitPosition >> 3] >> (7 - (bitPosition & 7))) & 1;
                    }

                    value = (value << 1) | bit;
                }

                builder.Append(Alphabet[value]);
            }

            return builder.ToString();
        }

    }
}
