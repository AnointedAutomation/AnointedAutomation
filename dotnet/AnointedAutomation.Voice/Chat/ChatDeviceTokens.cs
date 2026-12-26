// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Text;
using System.Security.Cryptography;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Device ids and relay tokens for chat sign-in: one Anointed Automation account, one device, one short-lived token.
    /// The host server mints a token after OpenID Connect sign-in, with the account's <c>sub</c> as the token user id and
    /// the device id as the token room id; the chat relay accepts only tokens that pass its <see cref="VoiceTokenValidator"/>.
    /// Identity keys are generated on the device and never pass through this type, which never logs the account subject or
    /// a token.
    /// </summary>
    public static class ChatDeviceTokens
    {
        /// <summary>Bytes of randomness in a device id (128 bits).</summary>
        public const int DeviceIdBytes = 16;

        /// <summary>Characters in a device id: the unpadded base64url form of <see cref="DeviceIdBytes"/> bytes.</summary>
        public const int DeviceIdLength = 22;

        /// <summary>Lifetime of a relay token in seconds, the voice token cap of 5 minutes.</summary>
        public const long RelayTokenLifetimeSeconds = 300;

        /// <summary>
        /// Mints a relay token for one account and one device, valid for <see cref="RelayTokenLifetimeSeconds"/> seconds.
        /// Call it only on the host server, after sign-in, with the account's <c>sub</c> and the device id the app sent.
        /// Throws <see cref="ArgumentException"/> when the subject is not a valid voice id (1 to 128 characters from
        /// <c>A-Z a-z 0-9 : _ - . @</c>, so a subject with a space or of 129 characters is refused) or when the device id is
        /// not valid, and <see cref="ArgumentNullException"/> when the issuer is null.
        /// </summary>
        public static string IssueRelayToken(VoiceTokenIssuer issuer, string accountSubject, string deviceId, DateTimeOffset issuedAt)
        {
            if (issuer == null)
            {
                throw new ArgumentNullException(nameof(issuer));
            }
            if (!VoiceProtocol.IsValidId(accountSubject))
            {
                throw new ArgumentException("Invalid chat account subject.", nameof(accountSubject));
            }
            if (!IsValidDeviceId(deviceId))
            {
                throw new ArgumentException("Invalid chat device id.", nameof(deviceId));
            }
            return issuer.Issue(accountSubject, deviceId, issuedAt, TimeSpan.FromSeconds(RelayTokenLifetimeSeconds));
        }

        /// <summary>
        /// True only for exactly <see cref="DeviceIdLength"/> characters from <c>A-Z a-z 0-9 - _</c>, the base64url alphabet
        /// without padding. Null, empty, another length and the base64 characters <c>=</c>, <c>+</c> and <c>/</c> are refused.
        /// </summary>
        public static bool IsValidDeviceId(string? deviceId)
        {
            if (deviceId == null || deviceId.Length != DeviceIdLength)
            {
                return false;
            }
            for (int i = 0; i < deviceId.Length; i++)
            {
                if (!IsDeviceIdChar(deviceId[i]))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Makes a new device id: 16 bytes from the operating system random generator, encoded base64url without padding.
        /// The id is not a secret; the app stores it next to (never inside) its identity keys.
        /// </summary>
        public static string NewDeviceId()
        {
            return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(DeviceIdBytes));
        }

        private static bool IsDeviceIdChar(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
        }
    }
}
