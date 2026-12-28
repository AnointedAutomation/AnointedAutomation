// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>Arguments of <see cref="ChatClient.Disconnected"/>.</summary>
    public sealed class ChatDisconnectedEventArgs : EventArgs
    {
        /// <summary>Creates the arguments.</summary>
        /// <param name="reason">The relay's close reason, or <see cref="VoiceCloseReason.None"/> when the transport was lost without one.</param>
        public ChatDisconnectedEventArgs(VoiceCloseReason reason)
        {
            Reason = reason;
        }

        /// <summary>The relay's close reason, or <see cref="VoiceCloseReason.None"/> when the transport was lost without one.</summary>
        public VoiceCloseReason Reason { get; }
    }
}
