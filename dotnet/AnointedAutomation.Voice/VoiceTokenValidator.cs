// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Voice
{

    /// <summary>Validates voice tokens without throwing: every failure is a <see cref="VoiceTokenError"/>.</summary>
    public sealed class VoiceTokenValidator
    {
        private readonly byte[] _secret;

        /// <summary>Creates a validator. Throws when the secret is shorter than 32 bytes.</summary>
        public VoiceTokenValidator(byte[] secret)
        {
            VoiceTokenFormat.RequireSecret(secret);
            _secret = (byte[])secret.Clone();
        }

        /// <summary>Checks shape, signature (constant time), ids, issue time, expiry and the 5 minute lifetime cap.</summary>
        public VoiceTokenError Validate(string? token, DateTimeOffset now, out VoiceToken? claims)
        {
            claims = null;
            if (token == null || token.Length == 0 || token.Length > VoiceProtocol.MaxTokenBytes)
            {
                return VoiceTokenError.Malformed;
            }
            int dot = token.IndexOf('.');
            if (dot <= 0 || dot == token.Length - 1 || token.IndexOf('.', dot + 1) >= 0)
            {
                return VoiceTokenError.Malformed;
            }
            string payloadPart = token.Substring(0, dot);
            string signaturePart = token.Substring(dot + 1);
            if (!Base64Url.IsValid(payloadPart.AsSpan()) || !Base64Url.IsValid(signaturePart.AsSpan()))
            {
                return VoiceTokenError.Malformed;
            }
            byte[] expected = VoiceTokenFormat.Sign(_secret, payloadPart);
            byte[] given = Base64Url.DecodeFromChars(signaturePart.AsSpan());
            if (!CryptographicOperations.FixedTimeEquals(expected, given))
            {
                return VoiceTokenError.BadSignature;
            }
            return ParseClaims(payloadPart, now, out claims);
        }

        private static VoiceTokenError ParseClaims(string payloadPart, DateTimeOffset now, out VoiceToken? claims)
        {
            claims = null;
            string text = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(payloadPart.AsSpan()));
            string[] parts = text.Split('|');
            if (parts.Length != 4)
            {
                return VoiceTokenError.Malformed;
            }
            long iat;
            long exp;
            if (!long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out iat)
                || !long.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out exp))
            {
                return VoiceTokenError.Malformed;
            }
            if (!VoiceProtocol.IsValidId(parts[0]) || !VoiceProtocol.IsValidId(parts[1]))
            {
                return VoiceTokenError.InvalidId;
            }
            if (exp <= iat || exp - iat > VoiceTokenFormat.MaxLifetimeSeconds)
            {
                return VoiceTokenError.LifetimeTooLong;
            }
            long nowSeconds = now.ToUnixTimeSeconds();
            if (iat > nowSeconds + VoiceTokenFormat.ClockSkewSeconds)
            {
                return VoiceTokenError.NotYetValid;
            }
            if (exp <= nowSeconds)
            {
                return VoiceTokenError.Expired;
            }
            claims = new VoiceToken(parts[0], parts[1], iat, exp);
            return VoiceTokenError.None;
        }

    }
}
