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
    /// The claims of a validated voice token. The user id comes ONLY from here (the server never trusts an id the client sends),
    /// and the room id is the opaque room the host API granted (a party, guild, proximity or room slug id).
    /// </summary>
    public sealed class VoiceToken
    {
        /// <summary>Creates the claims.</summary>
        public VoiceToken(string userId, string roomId, long issuedAtUnixSeconds, long expiresAtUnixSeconds)
        {
            UserId = userId;
            RoomId = roomId;
            IssuedAtUnixSeconds = issuedAtUnixSeconds;
            ExpiresAtUnixSeconds = expiresAtUnixSeconds;
        }

        /// <summary>Expiry time, Unix seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long ExpiresAtUnixSeconds { get; }

        /// <summary>Issue time, Unix seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long IssuedAtUnixSeconds { get; }

        /// <summary>The opaque room id the host API granted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string RoomId { get; }

        /// <summary>The user the host API authenticated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string UserId { get; }
    }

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

    /// <summary>Mints voice tokens. Used by the host API (and by the load client in tests against a spike deployment).</summary>
    public sealed class VoiceTokenIssuer
    {
        private readonly byte[] _secret;

        /// <summary>Creates an issuer. Throws when the secret is shorter than 32 bytes.</summary>
        public VoiceTokenIssuer(byte[] secret)
        {
            VoiceTokenFormat.RequireSecret(secret);
            _secret = (byte[])secret.Clone();
        }

        /// <summary>
        /// Mints a token for one user in one room. Only call this after the host API checked eligibility (18+ gate),
        /// membership and bans: the voice server trusts a valid token. Throws on invalid ids or a lifetime outside 1 to 300 s.
        /// </summary>
        public string Issue(string userId, string roomId, DateTimeOffset issuedAt, TimeSpan lifetime)
        {
            if (!VoiceProtocol.IsValidId(userId))
            {
                throw new ArgumentException("Invalid voice user id.", nameof(userId));
            }
            if (!VoiceProtocol.IsValidId(roomId))
            {
                throw new ArgumentException("Invalid voice room id.", nameof(roomId));
            }
            long seconds = (long)lifetime.TotalSeconds;
            if (seconds < 1 || seconds > VoiceTokenFormat.MaxLifetimeSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(lifetime), "Voice token lifetime must be 1 to 300 seconds.");
            }
            long iat = issuedAt.ToUnixTimeSeconds();
            string claims = userId + "|" + roomId + "|" + iat.ToString(CultureInfo.InvariantCulture) + "|" + (iat + seconds).ToString(CultureInfo.InvariantCulture);
            string payloadPart = Base64Url.EncodeToString(Encoding.ASCII.GetBytes(claims));
            string signaturePart = Base64Url.EncodeToString(VoiceTokenFormat.Sign(_secret, payloadPart));
            return payloadPart + "." + signaturePart;
        }
    }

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
