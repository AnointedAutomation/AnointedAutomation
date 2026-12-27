// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// One row of the owner's report queue: enough to triage a report without loading the released message.
    /// </summary>
    public sealed class ChatReportSummary
    {
        private readonly byte[] _messageId;

        /// <summary>Builds the summary of a report, for example one rebuilt with <c>ChatReport.Restore</c>.</summary>
        /// <param name="report">The full report.</param>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> is null.</exception>
        public ChatReportSummary(ChatReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            Id = report.Id;
            ReporterUserId = report.ReporterUserId;
            SenderUserId = report.SenderUserId;
            SenderDeviceId = report.SenderDeviceId;
            _messageId = report.MessageId.ToArray();
            ServerTimeMs = report.ServerTimeMs;
            State = report.State;
            CreatedUtc = report.CreatedUtc;
        }

        /// <summary>When the store accepted the report.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public DateTimeOffset CreatedUtc { get; }

        /// <summary>The report id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>The 16 byte message id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ReadOnlyMemory<byte> MessageId
        {
            get { return _messageId; }
        }

        /// <summary>The authenticated reporting user id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string ReporterUserId { get; }

        /// <summary>The sender device id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string SenderDeviceId { get; }

        /// <summary>The sender user id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string SenderUserId { get; }

        /// <summary>The relay receive time of the reported message.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public long ServerTimeMs { get; }

        /// <summary>The report state.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public ChatReportState State { get; }
    }
}
