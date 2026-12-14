// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Frame types on the chat relay wire. Every frame uses the voice frame header:
    /// [type: 1 byte][payload length: 2 bytes big endian][payload].
    /// </summary>
    public enum ChatFrameType : byte
    {
        /// <summary>Not a valid frame type.</summary>
        Unknown = 0,
        /// <summary>Client to server, first frame: the device token in ASCII.</summary>
        Hello = 0x21,
        /// <summary>Client to server: publish this device's identity, signed prekey and one-time prekeys.</summary>
        PublishBundle = 0x22,
        /// <summary>Client to server: fetch every device bundle of a user.</summary>
        FetchBundle = 0x23,
        /// <summary>Client to server: send one opaque envelope to one or more devices.</summary>
        Send = 0x24,
        /// <summary>Client to server: acknowledge a delivered message so it is removed from the queue.</summary>
        Ack = 0x25,
        /// <summary>Client to server keepalive; answered with <see cref="Pong"/> echoing the payload.</summary>
        Ping = 0x26,
        /// <summary>Client to server: report a received message with its franking key and message bytes.</summary>
        Report = 0x27,
        /// <summary>Server to client: the token was accepted.</summary>
        HelloOk = 0xA1,
        /// <summary>Server to client: a bundle publish result or a user's device bundles.</summary>
        BundleResult = 0xA2,
        /// <summary>Server to client: the result of one send.</summary>
        SendResult = 0xA3,
        /// <summary>Server to client: one queued or live message.</summary>
        Deliver = 0xA4,
        /// <summary>Server to client: the connection is closing; payload is one <see cref="VoiceCloseReason"/> byte.</summary>
        Closing = 0xA5,
        /// <summary>Server to client: answer to <see cref="Ping"/>, same payload.</summary>
        Pong = 0xA6,
        /// <summary>Server to client: the result of one report.</summary>
        ReportResult = 0xA7
    }
}
