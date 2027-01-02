// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Voice
{

    /// <summary>
    /// Shared token format: base64url("userId|roomId|iat|exp") + "." + base64url(HMAC-SHA256(secret, first part)).
    /// The host API mints with <see cref="VoiceTokenIssuer"/>; the voice server checks with <see cref="VoiceTokenValidator"/>.
    /// Both sides hold the same secret (at least 32 bytes), from configuration, never from the client.
    /// </summary>
    public static class VoiceTokenFormat
    {
        /// <summary>Clock skew tolerated on the issue time.</summary>
        public const long ClockSkewSeconds = 30;

        /// <summary>Longest token lifetime the server accepts (design 8.3: 5 minutes).</summary>
        public const long MaxLifetimeSeconds = 300;

        /// <summary>Smallest secret length.</summary>
        public const int MinSecretBytes = 32;

        internal static void RequireSecret(byte[] secret)
        {
            if (secret == null || secret.Length < MinSecretBytes)
            {
                throw new ArgumentException("The voice token secret must be at least 32 bytes.", nameof(secret));
            }
        }

        internal static byte[] Sign(byte[] secret, string payloadPart)
        {
            return HMACSHA256.HashData(secret, Encoding.ASCII.GetBytes(payloadPart));
        }
    }
}
