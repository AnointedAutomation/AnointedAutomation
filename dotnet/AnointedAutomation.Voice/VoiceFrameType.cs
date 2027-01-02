// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Frame types on the voice wire. Every frame is [type: 1 byte][payload length: 2 bytes big endian][payload].
    /// Values below 0x80 are sent by clients, values from 0x80 are sent by the server.
    /// </summary>
    public enum VoiceFrameType : byte
    {
        /// <summary>Not a valid frame type.</summary>
        Unknown = 0,
        /// <summary>Client to server, first frame: the signed voice token (ASCII).</summary>
        Hello = 0x01,
        /// <summary>Client to server: [sequence: 4 bytes big endian][Opus packet].</summary>
        Audio = 0x02,
        /// <summary>Client to server keepalive; answered with <see cref="Pong"/> echoing the payload.</summary>
        Ping = 0x03,
        /// <summary>Client to server: one encrypted audio, video or screen-share media fragment (see <see cref="AnointedAutomation.Voice.Media.MediaCipher"/>).</summary>
        Media = 0x05,
        /// <summary>Host API to server, first frame of a control connection: the control secret.</summary>
        ControlHello = 0x10,
        /// <summary>Host API to server: one encoded <see cref="VoiceControlCommand"/>.</summary>
        Control = 0x11,
        /// <summary>Server to client: the token was accepted and the client joined its room.</summary>
        HelloOk = 0x81,
        /// <summary>Server to client: [sender id length: 1 byte][sender id ASCII][sequence: 4 bytes][Opus packet].</summary>
        AudioOut = 0x82,
        /// <summary>Server to client: answer to <see cref="Ping"/>, same payload.</summary>
        Pong = 0x83,
        /// <summary>Server to client: the connection is closing; payload is one <see cref="VoiceCloseReason"/> byte.</summary>
        Closing = 0x84,
        /// <summary>Server to client: [sender id length: 1 byte][sender id ASCII][the client's Media payload unchanged].</summary>
        MediaOut = 0x85,
        /// <summary>Server to host API: one <see cref="VoiceControlStatus"/> byte per control command, in order.</summary>
        ControlAck = 0x91
    }
}
