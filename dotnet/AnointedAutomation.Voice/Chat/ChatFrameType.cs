// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Frame types on the chat relay wire, using the voice frame header
    /// <c>[type: 1 byte][payload length: 2 bytes big endian][payload]</c>. Values below 0x80 are sent by clients, values
    /// from 0x80 are sent by the relay, and none collides with <see cref="VoiceFrameType"/>.
    /// </summary>
    public enum ChatFrameType : byte
    {
        /// <summary>Not a valid frame type.</summary>
        Unknown = 0,
        /// <summary>Client to relay, first frame: the relay token in ASCII, at most <see cref="VoiceProtocol.MaxTokenBytes"/>.</summary>
        Hello = 0x21,
        /// <summary>Client to relay: the device's 32 byte identity key. The first key of a device id is pinned.</summary>
        PublishBundle = 0x22,
        /// <summary>Client to relay keepalive, up to <see cref="VoiceProtocol.MaxPingBytes"/>; answered with <see cref="Pong"/>.</summary>
        Ping = 0x26,
        /// <summary>Relay to client: the token was accepted; payload is one <see cref="ChatStatus"/> byte.</summary>
        HelloOk = 0xA1,
        /// <summary>Relay to client: the bundle result, <c>[status: 1 byte][device count: 2 bytes]</c>.</summary>
        BundleResult = 0xA2,
        /// <summary>Relay to client: the connection is closing; payload is one <see cref="VoiceCloseReason"/> byte.</summary>
        Closing = 0xA5,
        /// <summary>Relay to client: answer to <see cref="Ping"/>, same payload.</summary>
        Pong = 0xA6
    }
}
