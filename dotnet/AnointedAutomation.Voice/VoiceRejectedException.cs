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

    /// <summary>The server refused a voice or control connection; <see cref="Reason"/> says why.</summary>
    public sealed class VoiceRejectedException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public VoiceRejectedException(VoiceCloseReason reason) : base("Voice server refused the connection: " + reason.ToString())
        {
            Reason = reason;
        }

        /// <summary>The server's close reason (None when the stream just ended).</summary>
        public VoiceCloseReason Reason { get; }
    }
}
