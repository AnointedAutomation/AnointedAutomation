// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SEO.IndexNow
{

    /// <summary>Creates and checks IndexNow keys.</summary>
    public static class IndexNowKey
    {
        /// <summary>Creates a random key of <c>a</c>-<c>f</c> and <c>0</c>-<c>9</c>, ready to publish.</summary>
        /// <param name="length">Key length, 8 to 128. Defaults to 32.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The length is outside 8 to 128.</exception>
        public static string Create(int length = 32)
        {
            if (length < 8 || length > 128)
            {
                throw new ArgumentOutOfRangeException(nameof(length), "An IndexNow key is 8 to 128 characters.");
            }

            const string Alphabet = "0123456789abcdef";
            StringBuilder builder = new StringBuilder(length);
            byte[] buffer = new byte[length];
            RandomNumberGenerator.Fill(buffer);
            for (int i = 0; i < length; i++)
            {
                builder.Append(Alphabet[buffer[i] & 15]);
            }
            return builder.ToString();
        }

        /// <summary>
        /// The content of the key file, published at <c>https://{host}/{key}.txt</c>: the key itself.
        /// </summary>
        /// <param name="key">A valid key.</param>
        /// <returns>The file content, ending with a newline.</returns>
        /// <exception cref="ArgumentException">The key is not valid.</exception>
        public static string FileContent(string? key)
        {
            if (!IndexNowClient.IsValidKey(key))
            {
                throw new ArgumentException("An IndexNow key is 8 to 128 letters, digits or dashes.", nameof(key));
            }
            return key + "\n";
        }
    }
}
