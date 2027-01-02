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
}
