// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// The result of decrypting an envelope: the authenticated sender and the message content.
    /// </summary>
    public sealed class DecryptedEnvelope
    {
        internal DecryptedEnvelope(byte[] senderIdentityKey, string senderUserId, string? senderDeviceId, string? conversationId, byte[] content)
        {
            SenderIdentityKey = senderIdentityKey;
            SenderUserId = senderUserId;
            SenderDeviceId = senderDeviceId;
            ConversationId = conversationId;
            Content = content;
        }

        /// <summary>
        /// Gets the message content.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public byte[] Content { get; }

        /// <summary>
        /// Gets the conversation identifier, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ConversationId { get; }

        /// <summary>
        /// Gets the sender's device identifier, or null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? SenderDeviceId { get; }

        /// <summary>
        /// Gets the 32 byte Ed25519 identity public key of the sender.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public byte[] SenderIdentityKey { get; }

        /// <summary>
        /// Gets the sender's user identifier.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string SenderUserId { get; }
    }
}
