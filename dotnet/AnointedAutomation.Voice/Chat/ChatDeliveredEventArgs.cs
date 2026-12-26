// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>Arguments of <see cref="ChatClient.MessageDelivered"/>: one sealed message, never decrypted by the client.</summary>
    public sealed class ChatDeliveredEventArgs : EventArgs
    {
        /// <summary>Creates the arguments.</summary>
        /// <param name="message">The delivered sealed message.</param>
        public ChatDeliveredEventArgs(ChatQueuedMessage message)
        {
            ArgumentNullException.ThrowIfNull(message);
            Message = message;
        }

        /// <summary>The delivered sealed message. Acknowledge it with <see cref="ChatClient.AckAsync"/> once stored.</summary>
        public ChatQueuedMessage Message { get; }
    }
}
