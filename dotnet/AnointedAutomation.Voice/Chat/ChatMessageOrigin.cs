// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>The sender, message id and relay timestamp. The receiving constructor copies the byte arrays.</summary>
    public readonly struct ChatMessageOrigin
    {
        /// <summary>Groups the inputs for a ChatReport.</summary>
        /// <param name="senderUserId">The sender user id the recipient reports.</param>
        /// <param name="senderDeviceId">The sender device id the recipient reports.</param>
        /// <param name="messageId">The 16 byte message id.</param>
        /// <param name="serverTimeMs">The relay receive time the recipient reports.</param>
        public ChatMessageOrigin(string senderUserId, string senderDeviceId, byte[] messageId, long serverTimeMs)
        {
            SenderUserId = senderUserId;
            SenderDeviceId = senderDeviceId;
            MessageId = messageId;
            ServerTimeMs = serverTimeMs;
        }

        internal byte[] MessageId { get; }

        internal string SenderDeviceId { get; }

        internal string SenderUserId { get; }

        internal long ServerTimeMs { get; }
    }
}
