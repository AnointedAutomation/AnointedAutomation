// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
namespace AnointedAutomation.Voice
{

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
}
