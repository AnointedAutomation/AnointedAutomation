// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The readable part of a channel message: the epoch, the sender and the message id. The relay or receiver can
    /// read it before holding the epoch key, so the sender's identity key can be looked up first.
    /// </summary>
    public sealed class ChannelHeader
    {
        internal ChannelHeader(uint epoch, string senderUserId, string senderDeviceId, byte[] messageId)
        {
            Epoch = epoch;
            SenderUserId = senderUserId;
            SenderDeviceId = senderDeviceId;
            MessageId = new ReadOnlyMemory<byte>(messageId);
        }

        /// <summary>Gets the keyring epoch the message was encrypted with.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public uint Epoch { get; }

        /// <summary>Gets the 16 byte message identifier.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public ReadOnlyMemory<byte> MessageId { get; }

        /// <summary>Gets the sender device identifier.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string SenderDeviceId { get; }

        /// <summary>Gets the sender user identifier.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string SenderUserId { get; }
    }
}
