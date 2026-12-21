// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// One envelope held for one recipient device, with the metadata the relay stamped for abuse reporting. The envelope
    /// is opaque and is stored and forwarded unchanged.
    /// </summary>
    public sealed class ChatQueuedMessage
    {
        private readonly byte[] _commitment;
        private readonly byte[] _envelope;
        private readonly byte[] _messageId;
        private readonly byte[] _stamp;

        /// <summary>Creates a queued message.</summary>
        /// <param name="messageId">The 16 byte client message id.</param>
        /// <param name="senderUserId">The authenticated sender user id.</param>
        /// <param name="senderDeviceId">The authenticated sender device id.</param>
        /// <param name="serverTimeMs">The relay receive time in Unix milliseconds.</param>
        /// <param name="commitment">The 32 byte sender franking commitment.</param>
        /// <param name="stamp">The 32 byte relay franking stamp.</param>
        /// <param name="envelope">The opaque envelope bytes.</param>
        public ChatQueuedMessage(byte[] messageId, string senderUserId, string senderDeviceId, long serverTimeMs, byte[] commitment, byte[] stamp, byte[] envelope)
        {
            ArgumentNullException.ThrowIfNull(messageId);
            ArgumentNullException.ThrowIfNull(senderUserId);
            ArgumentNullException.ThrowIfNull(senderDeviceId);
            ArgumentNullException.ThrowIfNull(commitment);
            ArgumentNullException.ThrowIfNull(stamp);
            ArgumentNullException.ThrowIfNull(envelope);
            _messageId = (byte[])messageId.Clone();
            _commitment = (byte[])commitment.Clone();
            _stamp = (byte[])stamp.Clone();
            _envelope = (byte[])envelope.Clone();
            SenderUserId = senderUserId;
            SenderDeviceId = senderDeviceId;
            ServerTimeMs = serverTimeMs;
        }

        /// <summary>The 32 byte sender franking commitment.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ReadOnlyMemory<byte> Commitment
        {
            get { return _commitment; }
        }

        /// <summary>The opaque envelope bytes, unchanged.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public ReadOnlyMemory<byte> Envelope
        {
            get { return _envelope; }
        }

        /// <summary>The 16 byte client message id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ReadOnlyMemory<byte> MessageId
        {
            get { return _messageId; }
        }

        /// <summary>The authenticated sender device id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string SenderDeviceId { get; }

        /// <summary>The authenticated sender user id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string SenderUserId { get; }

        /// <summary>The relay receive time in Unix milliseconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long ServerTimeMs { get; }

        /// <summary>The 32 byte relay franking stamp.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public ReadOnlyMemory<byte> Stamp
        {
            get { return _stamp; }
        }
    }
}
