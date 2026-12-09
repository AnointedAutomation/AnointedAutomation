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

    /// <summary>Why the server closed a voice connection. Sent to the client in a <see cref="VoiceFrameType.Closing"/> frame.</summary>
    public enum VoiceCloseReason : byte
    {
        /// <summary>Not closed, or reason not known.</summary>
        None = 0,
        /// <summary>The token or control secret was rejected.</summary>
        AuthFailed = 1,
        /// <summary>TLS and the first frame did not complete within the pre-auth deadline.</summary>
        AuthTimeout = 2,
        /// <summary>A frame had a bad type or size.</summary>
        ProtocolViolation = 3,
        /// <summary>The client kept sending above its frame or byte rate.</summary>
        RateLimited = 4,
        /// <summary>The host API kicked the user from the room.</summary>
        Kicked = 5,
        /// <summary>The host API invalidated every session of the user (ban, age gate, logout).</summary>
        Invalidated = 6,
        /// <summary>The same user joined the same room on a newer connection.</summary>
        Replaced = 7,
        /// <summary>The host API closed the room.</summary>
        RoomClosed = 8,
        /// <summary>No frame arrived within the idle timeout.</summary>
        IdleTimeout = 9,
        /// <summary>The server is stopping.</summary>
        ServerShutdown = 10,
        /// <summary>A connection, per-address or room cap was reached.</summary>
        ServerFull = 11,
        /// <summary>The client stopped reading and a write did not finish within the write timeout.</summary>
        WriteTimeout = 12,
        /// <summary>The remote side closed the connection.</summary>
        RemoteClosed = 13
    }

    /// <summary>Why a voice token was rejected.</summary>
    public enum VoiceTokenError
    {
        /// <summary>The token is valid.</summary>
        None = 0,
        /// <summary>Wrong shape, bad encoding, wrong field count or unparsable numbers.</summary>
        Malformed = 1,
        /// <summary>The HMAC signature does not match.</summary>
        BadSignature = 2,
        /// <summary>The expiry time has passed.</summary>
        Expired = 3,
        /// <summary>The token lives longer than the maximum lifetime (5 minutes).</summary>
        LifetimeTooLong = 4,
        /// <summary>The issue time is in the future beyond the allowed clock skew.</summary>
        NotYetValid = 5,
        /// <summary>The user or room id is not a valid voice id.</summary>
        InvalidId = 6
    }

    /// <summary>Control commands the host API sends to the voice server.</summary>
    public enum VoiceControlOp : byte
    {
        /// <summary>Not a valid command.</summary>
        Unknown = 0,
        /// <summary>Replace the full set of speakers a listener may hear in a room.</summary>
        SetAllowed = 1,
        /// <summary>Add and remove speakers from a listener's allowed set in a room.</summary>
        ChangeAllowed = 2,
        /// <summary>Stop forwarding a user's audio in a room (the user still hears).</summary>
        Mute = 3,
        /// <summary>Forward a muted user's audio again.</summary>
        Unmute = 4,
        /// <summary>Drop the user's live connection to a room.</summary>
        Kick = 5,
        /// <summary>Drop every live connection of the user and reject tokens issued at or before now.</summary>
        Invalidate = 6,
        /// <summary>Drop every connection in the room and forget its sets and mutes.</summary>
        CloseRoom = 7
    }

    /// <summary>Result of one control command, sent back in a <see cref="VoiceFrameType.ControlAck"/> frame.</summary>
    public enum VoiceControlStatus : byte
    {
        /// <summary>No answer was read.</summary>
        Unknown = 0,
        /// <summary>The command was applied.</summary>
        Ok = 1,
        /// <summary>The command could not be decoded.</summary>
        Malformed = 2,
        /// <summary>The room limit was reached, so the room could not be created.</summary>
        RoomLimitReached = 3
    }
}
