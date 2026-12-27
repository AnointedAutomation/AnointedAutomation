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
        private readonly byte[] _commitment;
        private readonly byte[] _frankingKey;
        private readonly byte[] _message;
        private readonly byte[] _messageId;
        private readonly byte[] _stamp;

        /// <summary>Creates a report from the fields of a Report frame.</summary>
        /// <param name="reporterUserId">The authenticated reporting user id, set by the relay.</param>
        /// <param name="origin">The sender, message id and relay timestamp.</param>
        /// <param name="commitment">The 32 byte commitment.</param>
        /// <param name="stamp">The 32 byte relay stamp.</param>
        /// <param name="frankingKey">The 32 byte franking key the reporter reveals.</param>
        /// <param name="message">The message bytes the reporter reveals.</param>
        public ChatReport(string reporterUserId, ChatMessageOrigin origin, byte[] commitment, byte[] stamp, byte[] frankingKey, byte[] message)
        {
            string senderUserId = origin.SenderUserId;
            string senderDeviceId = origin.SenderDeviceId;
            byte[] messageId = origin.MessageId;
            long serverTimeMs = origin.ServerTimeMs;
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

        /// <summary>The 32 byte franking commitment.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public ReadOnlyMemory<byte> Commitment
        {
            get { return _commitment; }
        }

        /// <summary>When the store accepted the report.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public DateTimeOffset CreatedUtc { get; internal set; }

        /// <summary>The 32 byte franking key the reporter reveals.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public ReadOnlyMemory<byte> FrankingKey
        {
            get { return _frankingKey; }
        }

        /// <summary>The report id assigned by the store.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; internal set; } = string.Empty;

        /// <summary>The message bytes the reporter reveals.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public ReadOnlyMemory<byte> Message
        {
            get { return _message; }
        }

        /// <summary>The 16 byte message id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ReadOnlyMemory<byte> MessageId
        {
            get { return _messageId; }
        }

        /// <summary>The authenticated reporting user id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string ReporterUserId { get; }

        /// <summary>The sender device id the recipient reports.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string SenderDeviceId { get; }

        /// <summary>The sender user id the recipient reports.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string SenderUserId { get; }

        /// <summary>The relay receive time the recipient reports.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public long ServerTimeMs { get; }

        /// <summary>The 32 byte relay franking stamp.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public ReadOnlyMemory<byte> Stamp
        {
            get { return _stamp; }
        }

        /// <summary>The report state.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public ChatReportState State { get; internal set; }

        /// <summary>
        /// Rebuilds a report an <see cref="IChatStore"/> saved, with its id, creation time and state. The arrays are copied.
        /// </summary>
        /// <param name="id">The report id the store assigned; not blank.</param>
        /// <param name="reporterUserId">The authenticated user who reported.</param>
        /// <param name="origin">The reported message's sender ids, 16-byte message id and relay time.</param>
        /// <param name="commitment">The 32-byte sender franking commitment.</param>
        /// <param name="stamp">The 32-byte relay stamp.</param>
        /// <param name="frankingKey">The 32-byte franking key.</param>
        /// <param name="message">The disclosed message bytes.</param>
        /// <param name="createdUtc">When the store accepted the report; offset zero.</param>
        /// <param name="state">The queue state; a defined value.</param>
        /// <returns>The restored report.</returns>
        /// <exception cref="ArgumentNullException">A reference argument or an origin field is null.</exception>
        /// <exception cref="ArgumentException">The id is blank, a byte array has the wrong length or <paramref name="createdUtc"/> is not UTC.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="state"/> is not a defined value.</exception>
        public static ChatReport Restore(string id, string reporterUserId, ChatMessageOrigin origin, byte[] commitment, byte[] stamp, byte[] frankingKey, byte[] message, DateTimeOffset createdUtc, ChatReportState state)
        {
            return Restore(id, new ChatReport(reporterUserId, origin, commitment, stamp, frankingKey, message), createdUtc, state);
        }

        /// <summary>
        /// Rebuilds a saved report from a report built with the public constructor plus the id, creation time and state the
        /// store saved. The result is a new copy; <paramref name="content"/> is not changed.
        /// </summary>
        /// <param name="id">The report id the store assigned; not blank.</param>
        /// <param name="content">The report fields as saved (reporter, origin, commitment, stamp, franking key, message).</param>
        /// <param name="createdUtc">When the store accepted the report; offset zero.</param>
        /// <param name="state">The queue state; a defined value.</param>
        /// <returns>The restored report.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        /// <exception cref="ArgumentException">The id is blank, a byte array has the wrong length or <paramref name="createdUtc"/> is not UTC.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="state"/> is not a defined value.</exception>
        public static ChatReport Restore(string id, ChatReport content, DateTimeOffset createdUtc, ChatReportState state)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);
            ArgumentNullException.ThrowIfNull(content);
            ChatReport report = new ChatReport(content.ReporterUserId, new ChatMessageOrigin(content.SenderUserId, content.SenderDeviceId, content._messageId, content.ServerTimeMs), content._commitment, content._stamp, content._frankingKey, content._message);
            RequireLength(report._messageId, ChatCodec.MessageIdLength, nameof(content));
            RequireLength(report._commitment, ChatCodec.CommitmentLength, nameof(content));
            RequireLength(report._stamp, ChatCodec.StampLength, nameof(content));
            RequireLength(report._frankingKey, ChatCodec.CommitmentLength, nameof(content));
            if (createdUtc.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException("The creation time must have offset zero.", nameof(createdUtc));
            }

            if (!Enum.IsDefined(state))
            {
                throw new ArgumentOutOfRangeException(nameof(state), "The report state is not a defined value.");
            }

            report.Id = id;
            report.CreatedUtc = createdUtc;
            report.State = state;
            return report;
        }

        private static void RequireLength(byte[] value, int length, string name)
        {
            if (value.Length != length)
            {
                throw new ArgumentException("Expected " + length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes.", name);
            }
        }
    }
}
