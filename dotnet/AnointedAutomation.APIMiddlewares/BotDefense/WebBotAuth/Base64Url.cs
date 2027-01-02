// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{

    /// <summary>Base64url without padding, the encoding JWK members and HTTP Message Signature bytes use.</summary>
    public static class Base64Url
    {
        /// <summary>Decodes base64url (padding optional).</summary>
        /// <param name="value">The encoded text.</param>
        /// <returns>The bytes.</returns>
        /// <exception cref="FormatException">The text is not valid base64url.</exception>
        public static byte[] Decode(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            string padded = value.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2:
                    padded += "==";
                    break;
                case 3:
                    padded += "=";
                    break;
            }
            return Convert.FromBase64String(padded);
        }

        /// <summary>Encodes bytes as base64url without padding.</summary>
        /// <param name="value">The bytes.</param>
        /// <returns>The encoded text.</returns>
        public static string Encode(byte[] value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            return Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
