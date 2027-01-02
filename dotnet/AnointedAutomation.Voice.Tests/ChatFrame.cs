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

    /// <summary>One received chat frame.</summary>
    internal sealed class ChatFrame
    {
        internal ChatFrame(ChatFrameType type, byte[] payload)
        {
            Type = type;
            Payload = payload;
        }

        internal byte[] Payload { get; }

        internal ChatFrameType Type { get; }
    }
}

