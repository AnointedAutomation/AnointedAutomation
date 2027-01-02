// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System.Collections.Generic;

namespace AnointedAutomation.Voice
{
    /// <summary>A live member of a room as the registry sees it. The server's TLS connection implements it; tests use fakes.</summary>
    public interface IVoiceConnection
    {
        /// <summary>Server-assigned connection id (logged instead of anything about the person).</summary>
        long ConnectionId { get; }

        /// <summary>Room id from the validated token.</summary>
        string RoomId { get; }

        /// <summary>User id from the validated token.</summary>
        string UserId { get; }

        /// <summary>Closes the connection with a reason. Safe to call more than once and from any thread.</summary>
        void Close(VoiceCloseReason reason);

        /// <summary>Queues a whole outbound frame. Must not block; returns frames dropped to make room.</summary>
        int Enqueue(byte[] frame);

        /// <summary>Queues a whole outbound media frame in the separate media queue. Must not block; returns frames dropped to make room.</summary>
        int EnqueueMedia(byte[] frame);
    }
}
