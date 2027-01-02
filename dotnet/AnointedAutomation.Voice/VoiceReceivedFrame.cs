// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Binary;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Voice
{
    /// <summary>One frame read by <see cref="VoiceClient.ReceiveAsync"/>. Opus bytes live in the caller's buffer.</summary>
    public struct VoiceReceivedFrame
    {
        /// <summary>Why the server closed (Closing only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public VoiceCloseReason CloseReason { get; set; }

        /// <summary>Encrypted media payload bytes (MediaOut only, 0 otherwise).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int MediaLength { get; set; }

        /// <summary>Offset of the encrypted media payload in the buffer (MediaOut only, 0 otherwise).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int MediaOffset { get; set; }

        /// <summary>False when the stream ended or the frame was malformed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool Ok { get; set; }

        /// <summary>Opus bytes (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int OpusLength { get; set; }

        /// <summary>Offset of the Opus packet in the buffer (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int OpusOffset { get; set; }

        /// <summary>Server-stamped sender (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string? SenderId { get; set; }

        /// <summary>Sender's sequence number (AudioOut only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public uint Sequence { get; set; }

        /// <summary>AudioOut, Pong, Closing or HelloOk.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public VoiceFrameType Type { get; set; }
    }
}
