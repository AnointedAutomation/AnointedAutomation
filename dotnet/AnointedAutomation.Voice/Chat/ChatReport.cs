// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// One abuse report: a recipient reveals the franking key and message for a delivered envelope, and the owner can
    /// verify the relay's stamp and decide what to do. The message is content the reporter chose to disclose.
    /// </summary>
    public sealed class ChatReport
    {
        private readonly byte[] _messageId;
        private readonly byte[] _commitment;
        private readonly byte[] _stamp;
        private readonly byte[] _frankingKey;
        private readonly byte[] _message;

        /// <summary>Creates a report from the fields of a Report frame.</summary>
        /// <param name="reporterUserId">The authenticated reporting user id, set by the relay.</param>
        /// <param name="senderUserId">The sender user id the recipient reports.</param>
        /// <param name="senderDeviceId">The sender device id the recipient reports.</param>
        /// <param name="messageId">The 16 byte message id.</param>
        /// <param name="serverTimeMs">The relay receive time the recipient reports.</param>
        /// <param name="commitment">The 32 byte commitment.</param>
        /// <param name="stamp">The 32 byte relay stamp.</param>
        /// <param name="frankingKey">The 32 byte franking key the reporter reveals.</param>
        /// <param name="message">The message bytes the reporter reveals.</param>
        public ChatReport(string reporterUserId, string senderUserId, string senderDeviceId, byte[] messageId, long serverTimeMs, byte[] commitment, byte[] stamp, byte[] frankingKey, byte[] message)
        {
            ArgumentNullException.ThrowIfNull(reporterUserId);
            ArgumentNullException.ThrowIfNull(senderUserId);
            ArgumentNullException.ThrowIfNull(senderDeviceId);
            ArgumentNullException.ThrowIfNull(messageId);
            ArgumentNullException.ThrowIfNull(commitment);
            ArgumentNullException.ThrowIfNull(stamp);
            ArgumentNullException.ThrowIfNull(frankingKey);
            ArgumentNullException.ThrowIfNull(message);
            ReporterUserId = reporterUserId;
            SenderUserId = senderUserId;
            SenderDeviceId = senderDeviceId;
            _messageId = (byte[])messageId.Clone();
            ServerTimeMs = serverTimeMs;
            _commitment = (byte[])commitment.Clone();
            _stamp = (byte[])stamp.Clone();
            _frankingKey = (byte[])frankingKey.Clone();
            _message = (byte[])message.Clone();
        }

        /// <summary>The report id assigned by the store.</summary>
        public string Id { get; internal set; } = string.Empty;

        /// <summary>The authenticated reporting user id.</summary>
        public string ReporterUserId { get; }

        /// <summary>The sender user id the recipient reports.</summary>
        public string SenderUserId { get; }

        /// <summary>The sender device id the recipient reports.</summary>
        public string SenderDeviceId { get; }

        /// <summary>The 16 byte message id.</summary>
        public ReadOnlyMemory<byte> MessageId
        {
            get { return _messageId; }
        }

        /// <summary>The relay receive time the recipient reports.</summary>
        public long ServerTimeMs { get; }

        /// <summary>The 32 byte franking commitment.</summary>
        public ReadOnlyMemory<byte> Commitment
        {
            get { return _commitment; }
        }

        /// <summary>The 32 byte relay franking stamp.</summary>
        public ReadOnlyMemory<byte> Stamp
        {
            get { return _stamp; }
        }

        /// <summary>The 32 byte franking key the reporter reveals.</summary>
        public ReadOnlyMemory<byte> FrankingKey
        {
            get { return _frankingKey; }
        }

        /// <summary>The message bytes the reporter reveals.</summary>
        public ReadOnlyMemory<byte> Message
        {
            get { return _message; }
        }

        /// <summary>The report state.</summary>
        public ChatReportState State { get; internal set; }

        /// <summary>When the store accepted the report.</summary>
        public DateTimeOffset CreatedUtc { get; internal set; }
    }
}
