// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Concurrent;

namespace AnointedAutomation.Logging.Buffers
{
    /// <summary>Bounds the message queues owned by log-producing services.</summary>
    public abstract class BufferedLogSource
    {
        /// <summary>Maximum number of retained messages per queue.</summary>
        public const int MaxBufferedLogs = 1000;

        /// <summary>Adds a message and discards the oldest entries over the limit.</summary>
        /// <param name="messages">The queue owned by the caller.</param>
        /// <param name="message">The message to add.</param>
        protected static void AppendLog(ConcurrentQueue<LogMessage> messages, LogMessage message)
        {
            messages.Enqueue(message);
            while (messages.Count > MaxBufferedLogs)
            {
                if (!messages.TryDequeue(out _))
                {
                    break;
                }
            }
        }
    }
}
