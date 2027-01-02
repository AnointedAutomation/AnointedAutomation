// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Voice
{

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
}
