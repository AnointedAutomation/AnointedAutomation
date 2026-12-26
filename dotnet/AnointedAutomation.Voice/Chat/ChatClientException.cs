// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>A chat relay connection failed: the relay refused or closed it, or the transport was lost.</summary>
    public sealed class ChatClientException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="reason">The relay's close reason, or <see cref="VoiceCloseReason.None"/> when the transport was lost without one.</param>
        /// <param name="message">The description, with no message text, keys or tokens.</param>
        /// <param name="innerException">The transport failure, when there is one.</param>
        public ChatClientException(VoiceCloseReason reason, string message, Exception? innerException)
            : base(message, innerException)
        {
            Reason = reason;
        }

        /// <summary>The relay's close reason, or <see cref="VoiceCloseReason.None"/> when the transport was lost without one.</summary>
        public VoiceCloseReason Reason { get; }
    }
}
