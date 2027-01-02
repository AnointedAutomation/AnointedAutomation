// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice.Chat;

namespace AnointedAutomation.Voice.Tests
{

    /// <summary>The relay closed the connection with a reason during the handshake.</summary>
    public sealed class ChatRejectedException : Exception
    {
        /// <summary>Creates the exception with the close reason.</summary>
        /// <param name="reason">The close reason the relay sent.</param>
        public ChatRejectedException(VoiceCloseReason reason)
            : base("The chat relay rejected the connection: " + reason.ToString() + ".")
        {
            Reason = reason;
        }

        /// <summary>The close reason the relay sent.</summary>
        public VoiceCloseReason Reason { get; }
    }
}

